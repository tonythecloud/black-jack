using System.Collections.Generic;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Live TCP multiplayer lobby. Displays connected devices and lets the host start the match.
/// </summary>
public partial class Lobby : Control
{
    private const string TitleScenePath = "res://scenes/title/TitleScreen.tscn";
    private const string MainTableScenePath = "res://scenes/MainTable.tscn";

    private Label _roomCodeLabel = null!;
    private Label _roleLabel = null!;
    private Label _playerLabel = null!;
    private Button _startButton = null!;
    private Button _leaveButton = null!;

    public override void _Ready()
    {
        GameSession session = GameSession.Instance;
        TcpSessionService? network = session.Network;

        _roomCodeLabel = GetNode<Label>("%RoomCodeLabel");
        _roleLabel = GetNode<Label>("%RoleLabel");
        _playerLabel = GetNode<Label>("%PlayerLabel");
        _startButton = GetNode<Button>("%StartButton");
        _leaveButton = GetNode<Button>("%LeaveButton");

        _roomCodeLabel.Text = $"Room code: {session.RoomCode}";
        _roleLabel.Text = session.Role == SessionRole.Host
            ? $"{session.PlayerName}, you're the host (Asiento {session.AssignedSeatIndex + 1}). Share the IP with your friends."
            : $"{session.PlayerName}, you're connected (Asiento {session.AssignedSeatIndex + 1}). Waiting for the host to start…";

        _startButton.Visible = session.Role == SessionRole.Host;
        _startButton.Pressed += OnStartPressed;
        _leaveButton.Pressed += OnLeavePressed;

        if (network is not null)
        {
            network.LobbyUpdated += OnLobbyUpdated;
            network.GameStarted += OnGameStarted;
            network.Disconnected += OnDisconnected;

            if (network.LatestLobby is not null)
            {
                OnLobbyUpdated(network.LatestLobby);
            }
        }

        (_startButton.Visible ? _startButton : _leaveButton).GrabFocus();
    }

    public override void _ExitTree()
    {
        TcpSessionService? network = GameSession.Instance?.Network;
        if (network is not null)
        {
            network.LobbyUpdated -= OnLobbyUpdated;
            network.GameStarted -= OnGameStarted;
            network.Disconnected -= OnDisconnected;
        }
    }

    private void OnLobbyUpdated(LobbyStateDto lobby)
    {
        List<string> lines = [$"Jugadores conectados ({lobby.Players.Count}/{lobby.MaxPlayers}):"];
        foreach (LobbyPlayerDto p in lobby.Players)
        {
            string tag = p.IsHost ? " [HOST]" : " [CONECTADO]";
            string you = p.SeatIndex == GameSession.Instance.AssignedSeatIndex ? " [TÚ]" : "";
            lines.Add($"• Asiento {p.SeatIndex + 1}: {p.Name}{you}{tag}");
        }

        _playerLabel.Text = string.Join("\n", lines);
    }

    private void OnStartPressed()
    {
        GameSession.Instance.Network?.StartGame();
    }

    private void OnGameStarted()
    {
        GetTree().ChangeSceneToFile(MainTableScenePath);
    }

    private void OnLeavePressed()
    {
        GameSession.Instance.Leave();
        GetTree().ChangeSceneToFile(TitleScenePath);
    }

    private void OnDisconnected(string reason)
    {
        GameSession.Instance.Leave();
        GetTree().ChangeSceneToFile(TitleScenePath);
    }
}
