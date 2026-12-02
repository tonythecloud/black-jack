using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Real TCP socket implementation of ISessionService for LAN/Wi-Fi multiplayer.
/// Host runs a TcpListener + authoritative TableController; each connected device
/// gets its own fixed seat index so every screen renders its own [TÚ] perspective.
/// </summary>
public sealed class TcpSessionService : ISessionService
{
    private static readonly int[] SeatAssignmentOrder = [2, 1, 3, 0, 4];

    private sealed class ConnectedClient
    {
        public string Id { get; } = Guid.NewGuid().ToString("N")[..8];
        public int SeatIndex { get; }
        public string Name { get; }
        public TcpClient Tcp { get; }
        public StreamWriter Writer { get; }
        public SemaphoreSlim WriteLock { get; } = new(1, 1);

        public ConnectedClient(int seatIndex, string name, TcpClient tcp, StreamWriter writer)
        {
            SeatIndex = seatIndex;
            Name = name;
            Tcp = tcp;
            Writer = writer;
        }
    }

    private readonly object _hostLock = new();
    private readonly List<ConnectedClient> _clients = [];

    private TcpListener? _listener;
    private CancellationTokenSource? _hostCts;
    private HostOptions? _hostOptions;
    private int _hostSeatIndex = 2;
    private bool _gameStarted;
    private TableController? _boundController;

    private TcpClient? _clientTcp;
    private StreamWriter? _clientWriter;
    private readonly SemaphoreSlim _clientWriteLock = new(1, 1);
    private CancellationTokenSource? _clientCts;

    public bool IsHost => _listener is not null;
    public bool IsClient => _clientTcp is not null;
    public int LocalSeatIndex { get; private set; } = -1;
    public LobbyStateDto? LatestLobby { get; private set; }
    public TableSnapshotDto? LatestSnapshot { get; private set; }

    public event Action<LobbyStateDto>? LobbyUpdated;
    public event Action? GameStarted;
    public event Action<TableSnapshotDto>? SnapshotReceived;
    public event Action<string>? Disconnected;

    public Task<SessionResult> HostAsync(HostOptions options, CancellationToken cancel)
    {
        Disconnect();

        try
        {
            int maxPlayers = Math.Clamp(options.MaxPlayers, 1, TableController.SeatCount);
            _hostOptions = options with { MaxPlayers = maxPlayers };
            _hostSeatIndex = SeatAssignmentOrder[0];
            LocalSeatIndex = _hostSeatIndex;
            _gameStarted = false;

            _listener = new TcpListener(IPAddress.Any, GameSession.DefaultPort);
            _listener.Start();

            _hostCts = new CancellationTokenSource();
            string roomCode = $"{RoomCode.LanAddress()}:{GameSession.DefaultPort}";
            GameSession.Instance.AssignedSeatIndex = _hostSeatIndex;

            LobbyStateDto lobby = BuildLobbySnapshot(roomCode);
            LatestLobby = lobby;
            EmitOnMainThread(() => LobbyUpdated?.Invoke(lobby));

            _ = Task.Run(() => AcceptLoopAsync(_listener, roomCode, _hostCts.Token));

            return Task.FromResult(SessionResult.Ok(roomCode));
        }
        catch (SocketException ex)
        {
            Disconnect();
            return Task.FromResult(SessionResult.Fail(
                SessionError.ConnectionFailed,
                $"Could not open port {GameSession.DefaultPort}: {ex.Message}"));
        }
    }

    public async Task<SessionResult> JoinAsync(JoinOptions options, CancellationToken cancel)
    {
        Disconnect();

        if (!RoomCode.TryParse(options.RoomCode, out string host, out int port))
        {
            return SessionResult.Fail(
                SessionError.InvalidCode,
                "Invalid room code. Use the host's IP, e.g. 192.168.1.20");
        }

        TcpClient tcp = new() { NoDelay = true };
        using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(6));

        try
        {
            await tcp.ConnectAsync(host, port, timeoutCts.Token);

            NetworkStream stream = tcp.GetStream();
            StreamReader reader = new(stream, Encoding.UTF8, leaveOpen: true);
            StreamWriter writer = new(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };

            string helloLine = NetworkJson.SerializeLine(new ClientMessage
            {
                Type = ClientMessageTypes.Hello,
                PlayerName = options.PlayerName.Trim()
            });
            await writer.WriteLineAsync(helloLine);

            string? welcomeLine = await reader.ReadLineAsync(timeoutCts.Token);
            if (string.IsNullOrWhiteSpace(welcomeLine))
            {
                tcp.Dispose();
                return SessionResult.Fail(SessionError.ConnectionFailed, "Host closed the connection.");
            }

            ServerMessage? welcome = NetworkJson.Deserialize<ServerMessage>(welcomeLine);
            if (welcome is null || welcome.Type != ServerMessageTypes.Welcome || !welcome.Accepted)
            {
                tcp.Dispose();
                SessionError err = welcome?.Error ?? SessionError.ConnectionFailed;
                string msg = string.IsNullOrWhiteSpace(welcome?.Message) ? "Could not join room." : welcome.Message;
                return SessionResult.Fail(err, msg);
            }

            _clientTcp = tcp;
            _clientWriter = writer;
            _clientCts = new CancellationTokenSource();
            LocalSeatIndex = welcome.AssignedSeatIndex;
            GameSession.Instance.AssignedSeatIndex = welcome.AssignedSeatIndex;

            _ = Task.Run(() => ClientReadLoopAsync(reader, _clientCts.Token));

            return SessionResult.Ok($"{host}:{port}");
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            tcp.Dispose();
            return SessionResult.Fail(SessionError.Timeout, "Connection timed out. Check the host IP and firewall.");
        }
        catch (OperationCanceledException)
        {
            tcp.Dispose();
            throw;
        }
        catch (Exception)
        {
            tcp.Dispose();
            return SessionResult.Fail(
                SessionError.ConnectionFailed,
                "Couldn't connect. Is the host's game open on the same Wi-Fi/LAN?");
        }
    }

    /// <summary>Host-only: starts the match and moves all connected devices from Lobby to MainTable.</summary>
    public void StartGame()
    {
        if (!IsHost)
        {
            return;
        }

        lock (_hostLock)
        {
            _gameStarted = true;
        }

        BroadcastServerMessage(new ServerMessage { Type = ServerMessageTypes.StartGame });
        EmitOnMainThread(() => GameStarted?.Invoke());
    }

    /// <summary>
    /// Host-only: binds the live TableController inside MainTable so remote devices are seated
    /// and every state change is automatically broadcast to all connected clients.
    /// </summary>
    public void BindHostController(TableController controller)
    {
        if (!IsHost)
        {
            return;
        }

        UnbindHostController();
        _boundController = controller;

        int startingChips = _hostOptions?.StartingChips ?? TableController.DefaultStartingMoney;
        string hostName = _hostOptions?.PlayerName ?? GameSession.Instance.PlayerName;

        controller.SitPlayer(_hostSeatIndex, hostName, startingChips, isRemote: false, connectionId: "HOST");

        List<ConnectedClient> snapshotClients;
        lock (_hostLock)
        {
            snapshotClients = [.. _clients];
        }

        foreach (ConnectedClient client in snapshotClients)
        {
            controller.SitPlayer(client.SeatIndex, client.Name, startingChips, isRemote: true, connectionId: client.Id);
        }

        controller.StateChanged += OnHostControllerStateChanged;
        BroadcastTableSnapshot();
    }

    public void UnbindHostController()
    {
        if (_boundController is not null)
        {
            _boundController.StateChanged -= OnHostControllerStateChanged;
            _boundController = null;
        }
    }

    public void SendBetChip(int chipValue) => SendClientMessage(new ClientMessage { Type = ClientMessageTypes.BetChip, ChipValue = chipValue });
    public void SendClearBet() => SendClientMessage(new ClientMessage { Type = ClientMessageTypes.ClearBet });
    public void SendHit() => SendClientMessage(new ClientMessage { Type = ClientMessageTypes.Hit });
    public void SendStand() => SendClientMessage(new ClientMessage { Type = ClientMessageTypes.Stand });
    public void SendSplit() => SendClientMessage(new ClientMessage { Type = ClientMessageTypes.Split });

    public void Disconnect()
    {
        UnbindHostController();

        if (_listener is not null)
        {
            BroadcastServerMessage(new ServerMessage
            {
                Type = ServerMessageTypes.RoomClosed,
                Reason = "El host cerró la sala."
            });

            try { _hostCts?.Cancel(); } catch { }
            try { _listener.Stop(); } catch { }
            _listener = null;
            _hostCts?.Dispose();
            _hostCts = null;

            lock (_hostLock)
            {
                foreach (ConnectedClient c in _clients)
                {
                    try { c.Tcp.Close(); } catch { }
                    c.WriteLock.Dispose();
                }
                _clients.Clear();
            }
        }

        if (_clientTcp is not null)
        {
            try
            {
                SendClientMessage(new ClientMessage { Type = ClientMessageTypes.Leave });
            }
            catch { }

            try { _clientCts?.Cancel(); } catch { }
            try { _clientTcp.Close(); } catch { }
            _clientTcp = null;
            _clientWriter = null;
            _clientCts?.Dispose();
            _clientCts = null;
        }

        LocalSeatIndex = -1;
        LatestLobby = null;
        LatestSnapshot = null;
        _gameStarted = false;
    }

    private async Task AcceptLoopAsync(TcpListener listener, string roomCode, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient tcp;
            try
            {
                tcp = await listener.AcceptTcpClientAsync(ct);
                tcp.NoDelay = true;
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (SocketException)
            {
                break;
            }

            _ = Task.Run(() => HandleIncomingClientAsync(tcp, roomCode, ct));
        }
    }

    private async Task HandleIncomingClientAsync(TcpClient tcp, string roomCode, CancellationToken ct)
    {
        ConnectedClient? registered = null;
        try
        {
            NetworkStream stream = tcp.GetStream();
            using StreamReader reader = new(stream, Encoding.UTF8, leaveOpen: true);
            using StreamWriter writer = new(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };

            string? helloLine = await reader.ReadLineAsync(ct);
            ClientMessage? hello = string.IsNullOrWhiteSpace(helloLine)
                ? null
                : NetworkJson.Deserialize<ClientMessage>(helloLine);

            if (hello is null || hello.Type != ClientMessageTypes.Hello)
            {
                tcp.Close();
                return;
            }

            string playerName = string.IsNullOrWhiteSpace(hello.PlayerName) ? "Jugador" : hello.PlayerName.Trim();

            int assignedSeat = -1;
            string? rejectReason = null;
            SessionError rejectErr = SessionError.None;

            lock (_hostLock)
            {
                int maxPlayers = _hostOptions?.MaxPlayers ?? TableController.SeatCount;
                if (_gameStarted)
                {
                    rejectErr = SessionError.RoomFull;
                    rejectReason = "La partida ya comenzó.";
                }
                else if (1 + _clients.Count >= maxPlayers)
                {
                    rejectErr = SessionError.RoomFull;
                    rejectReason = "La sala está llena.";
                }
                else
                {
                    assignedSeat = FindNextFreeSeatLocked();
                    if (assignedSeat < 0)
                    {
                        rejectErr = SessionError.RoomFull;
                        rejectReason = "No hay asientos disponibles.";
                    }
                    else
                    {
                        registered = new ConnectedClient(assignedSeat, playerName, tcp, writer);
                        _clients.Add(registered);
                    }
                }
            }

            if (registered is null)
            {
                string rejectJson = NetworkJson.SerializeLine(new ServerMessage
                {
                    Type = ServerMessageTypes.Welcome,
                    Accepted = false,
                    Error = rejectErr,
                    Message = rejectReason
                });
                await writer.WriteLineAsync(rejectJson);
                tcp.Close();
                return;
            }

            string welcomeJson = NetworkJson.SerializeLine(new ServerMessage
            {
                Type = ServerMessageTypes.Welcome,
                Accepted = true,
                AssignedSeatIndex = assignedSeat
            });
            await WriteLineLockedAsync(registered, welcomeJson);

            LobbyStateDto lobby = BuildLobbySnapshot(roomCode);
            LatestLobby = lobby;
            BroadcastServerMessage(new ServerMessage { Type = ServerMessageTypes.LobbyState, Lobby = lobby });
            EmitOnMainThread(() => LobbyUpdated?.Invoke(lobby));

            while (!ct.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(ct);
                if (line is null)
                {
                    break;
                }

                ClientMessage? msg = NetworkJson.Deserialize<ClientMessage>(line);
                if (msg is null)
                {
                    continue;
                }

                if (msg.Type == ClientMessageTypes.Leave)
                {
                    break;
                }

                ConnectedClient sender = registered;
                EmitOnMainThread(() => ApplyRemoteCommandOnMainThread(sender, msg));
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException)
        {
        }
        catch (SocketException)
        {
        }
        finally
        {
            if (registered is not null)
            {
                bool removed;
                lock (_hostLock)
                {
                    removed = _clients.Remove(registered);
                }

                if (removed)
                {
                    int leftSeat = registered.SeatIndex;
                    LobbyStateDto lobby = BuildLobbySnapshot(roomCode);
                    LatestLobby = lobby;
                    BroadcastServerMessage(new ServerMessage { Type = ServerMessageTypes.LobbyState, Lobby = lobby });
                    EmitOnMainThread(() =>
                    {
                        LobbyUpdated?.Invoke(lobby);
                        HandleRemoteDisconnectOnTable(leftSeat);
                    });
                }

                registered.WriteLock.Dispose();
            }

            try { tcp.Close(); } catch { }
        }
    }

    private void ApplyRemoteCommandOnMainThread(ConnectedClient sender, ClientMessage msg)
    {
        if (_boundController is null)
        {
            return;
        }

        int seat = sender.SeatIndex;
        switch (msg.Type)
        {
            case ClientMessageTypes.BetChip:
                _boundController.AddBetChip(seat, msg.ChipValue);
                break;
            case ClientMessageTypes.ClearBet:
                _boundController.ClearBet(seat);
                break;
            case ClientMessageTypes.Hit:
                if (_boundController.Phase == TablePhase.PlayerTurns && _boundController.ActiveSeatIndex == seat)
                {
                    _boundController.Hit();
                }
                break;
            case ClientMessageTypes.Stand:
                if (_boundController.Phase == TablePhase.PlayerTurns && _boundController.ActiveSeatIndex == seat)
                {
                    _boundController.Stand();
                }
                break;
            case ClientMessageTypes.Split:
                if (_boundController.Phase == TablePhase.PlayerTurns && _boundController.ActiveSeatIndex == seat)
                {
                    _boundController.Split();
                }
                break;
        }
    }

    private void HandleRemoteDisconnectOnTable(int seatIndex)
    {
        if (_boundController is null)
        {
            return;
        }

        // If the player disconnects on their active turn, auto-stand so the game never freezes.
        if (_boundController.Phase == TablePhase.PlayerTurns && _boundController.ActiveSeatIndex == seatIndex)
        {
            _boundController.Stand();
        }
        else if (_boundController.Phase != TablePhase.PlayerTurns)
        {
            _boundController.LeaveSeat(seatIndex);
        }
    }

    private void OnHostControllerStateChanged()
    {
        BroadcastTableSnapshot();
    }

    private void BroadcastTableSnapshot()
    {
        if (_boundController is null)
        {
            return;
        }

        TableSnapshotDto snapshot = BuildTableSnapshot(_boundController);
        LatestSnapshot = snapshot;
        BroadcastServerMessage(new ServerMessage
        {
            Type = ServerMessageTypes.TableSnapshot,
            Snapshot = snapshot
        });
    }

    private static TableSnapshotDto BuildTableSnapshot(TableController controller)
    {
        TableSnapshotDto dto = new()
        {
            Phase = controller.Phase,
            ActiveSeatIndex = controller.ActiveSeatIndex,
            DealerHoleCardHidden = controller.DealerHoleCardHidden,
            DeckCount = controller.Deck.Cards.Count,
            StatusMessage = controller.StatusMessage,
            CanStartRound = controller.CanStartRound(),
            CanSplitActiveHand = controller.CanSplitActiveHand(),
        };

        for (int i = 0; i < controller.Dealer.Hand.Cards.Count; i++)
        {
            bool hide = controller.DealerHoleCardHidden && i == 1;
            Card card = controller.Dealer.Hand.Cards[i];
            dto.DealerCards.Add(hide
                ? new CardDto { FaceDown = true }
                : new CardDto { Suit = card.Suit, Rank = card.Rank, FaceDown = false });
        }

        foreach (TableSeatState seat in controller.Seats)
        {
            SeatSnapshotDto seatDto = new()
            {
                SeatIndex = seat.SeatIndex,
                IsOccupied = seat.IsOccupied,
                PlayerName = seat.Player?.Name ?? "",
                Money = seat.Player?.Money ?? 0,
                PendingBet = seat.PendingBet,
                ActiveHandIndex = seat.ActiveHandIndex,
                IsParticipatingInRound = seat.IsParticipatingInRound,
                HandBets = [.. seat.HandBets]
            };

            foreach (Hand hand in seat.Hands)
            {
                seatDto.Hands.Add(hand.Cards.Select(c => new CardDto
                {
                    Suit = c.Suit,
                    Rank = c.Rank,
                    FaceDown = false
                }).ToList());
            }

            foreach (RoundSettlement? outcome in seat.HandOutcomes)
            {
                seatDto.HandOutcomes.Add(outcome.HasValue
                    ? new OutcomeDto
                    {
                        Outcome = outcome.Value.Outcome,
                        Payout = outcome.Value.Payout,
                        Label = outcome.Value.Label
                    }
                    : null);
            }

            dto.Seats.Add(seatDto);
        }

        return dto;
    }

    private async Task ClientReadLoopAsync(StreamReader reader, CancellationToken ct)
    {
        string closeReason = "Se perdió la conexión con el host.";
        try
        {
            while (!ct.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(ct);
                if (line is null)
                {
                    break;
                }

                ServerMessage? msg = NetworkJson.Deserialize<ServerMessage>(line);
                if (msg is null)
                {
                    continue;
                }

                switch (msg.Type)
                {
                    case ServerMessageTypes.LobbyState when msg.Lobby is not null:
                        LobbyStateDto lobby = msg.Lobby;
                        LatestLobby = lobby;
                        EmitOnMainThread(() => LobbyUpdated?.Invoke(lobby));
                        break;
                    case ServerMessageTypes.StartGame:
                        EmitOnMainThread(() => GameStarted?.Invoke());
                        break;
                    case ServerMessageTypes.TableSnapshot when msg.Snapshot is not null:
                        TableSnapshotDto snap = msg.Snapshot;
                        LatestSnapshot = snap;
                        EmitOnMainThread(() => SnapshotReceived?.Invoke(snap));
                        break;
                    case ServerMessageTypes.RoomClosed:
                        closeReason = string.IsNullOrWhiteSpace(msg.Reason) ? closeReason : msg.Reason;
                        return;
                }
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (IOException)
        {
        }
        catch (SocketException)
        {
        }
        finally
        {
            if (!ct.IsCancellationRequested)
            {
                string reason = closeReason;
                EmitOnMainThread(() => Disconnected?.Invoke(reason));
            }
        }
    }

    private void SendClientMessage(ClientMessage msg)
    {
        if (_clientWriter is null)
        {
            return;
        }

        string line = NetworkJson.SerializeLine(msg);
        StreamWriter writer = _clientWriter;
        _ = Task.Run(async () =>
        {
            await _clientWriteLock.WaitAsync();
            try
            {
                await writer.WriteLineAsync(line);
            }
            catch { }
            finally
            {
                _clientWriteLock.Release();
            }
        });
    }

    private void BroadcastServerMessage(ServerMessage msg)
    {
        string line = NetworkJson.SerializeLine(msg);
        List<ConnectedClient> targets;
        lock (_hostLock)
        {
            targets = [.. _clients];
        }

        foreach (ConnectedClient client in targets)
        {
            _ = WriteLineLockedAsync(client, line);
        }
    }

    private static async Task WriteLineLockedAsync(ConnectedClient client, string line)
    {
        try
        {
            await client.WriteLock.WaitAsync();
            try
            {
                await client.Writer.WriteLineAsync(line);
            }
            finally
            {
                client.WriteLock.Release();
            }
        }
        catch
        {
        }
    }

    private int FindNextFreeSeatLocked()
    {
        HashSet<int> used = [_hostSeatIndex];
        foreach (ConnectedClient c in _clients)
        {
            used.Add(c.SeatIndex);
        }

        foreach (int seat in SeatAssignmentOrder)
        {
            if (!used.Contains(seat))
            {
                return seat;
            }
        }

        return -1;
    }

    private LobbyStateDto BuildLobbySnapshot(string roomCode)
    {
        HostOptions opts = _hostOptions ?? new HostOptions(GameSession.Instance.PlayerName, 5, 10, TableController.DefaultStartingMoney);
        LobbyStateDto dto = new()
        {
            RoomCode = roomCode,
            MaxPlayers = opts.MaxPlayers,
            MinBet = opts.MinBet,
            StartingChips = opts.StartingChips,
        };

        dto.Players.Add(new LobbyPlayerDto
        {
            SeatIndex = _hostSeatIndex,
            Name = opts.PlayerName,
            IsHost = true
        });

        lock (_hostLock)
        {
            foreach (ConnectedClient c in _clients)
            {
                dto.Players.Add(new LobbyPlayerDto
                {
                    SeatIndex = c.SeatIndex,
                    Name = c.Name,
                    IsHost = false
                });
            }
        }

        dto.Players.Sort((a, b) => a.SeatIndex.CompareTo(b.SeatIndex));
        return dto;
    }

    private static void EmitOnMainThread(Action action)
    {
        Callable.From(action).CallDeferred();
    }
}
