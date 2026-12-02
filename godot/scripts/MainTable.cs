using System;
using System.Collections.Generic;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Godot 4 C# root UI controller for Socket Jack 21.
/// Supports:
/// 1) Local hot-seat play (single device, 1..5 seats)
/// 2) TCP Multiplayer Host (authoritative TableController bound to TcpSessionService)
/// 3) TCP Multiplayer Client (renders live TableSnapshotDto updates and sends actions over TCP)
/// </summary>
public partial class MainTable : Control
{
    private const int HostViewIndex = -1;
    private const string TitleScenePath = "res://scenes/title/TitleScreen.tscn";

    private readonly TableController _controller = new();
    private readonly List<SeatView> _seatViews = [];
    private PackedScene _cardScene = null!;
    private AudioManager _audio = null!;

    private Button? _backToMenuButton;
    private OptionButton _viewSelector = null!;
    private Button _musicToggleButton = null!;
    private Button _sfxToggleButton = null!;
    private Label _statusBanner = null!;
    private Label _deckCountLabel = null!;
    private Label _dealerScoreLabel = null!;
    private Control _dealerCardsArea = null!;

    private HBoxContainer _bettingControls = null!;
    private HBoxContainer _turnControls = null!;
    private HBoxContainer _roundOverControls = null!;
    private Label _selectedSeatLabel = null!;
    private Label _turnWaitLabel = null!;
    private Button _dealButton = null!;
    private Button _clearBetButton = null!;
    private Button _hitButton = null!;
    private Button _standButton = null!;
    private Button _splitButton = null!;
    private Button _nextRoundButton = null!;

    private PanelContainer _joinModal = null!;
    private Label _joinModalTitle = null!;
    private LineEdit _nameInput = null!;
    private SpinBox _moneyInput = null!;
    private Button _confirmJoinButton = null!;
    private Button _cancelJoinButton = null!;

    private TcpSessionService? _network;
    private bool _isNetworkHost;
    private bool _isNetworkClient;
    private TableSnapshotDto? _latestClientSnapshot;

    private int _viewedSeatIndex = 2;
    private int _selectedSeatForBet = 2;
    private int _pendingJoinSeat = -1;
    private int _lastDealerCardCount;
    private bool _wasDealerHoleCardHidden;
    private TablePhase _lastPhase = TablePhase.Betting;
    private bool _updatingViewSelector;

    public int ViewedSeatIndex => _viewedSeatIndex;

    public override void _Ready()
    {
        _cardScene = ResourceLoader.Load<PackedScene>("res://scenes/CardView.tscn");

        _audio = new AudioManager { Name = "AudioManager" };
        AddChild(_audio);

        _backToMenuButton = GetNodeOrNull<Button>("TopBar/Margin/HBox/BackToMenuButton");
        _viewSelector = GetNode<OptionButton>("TopBar/Margin/HBox/ViewSelector");
        _musicToggleButton = GetNode<Button>("TopBar/Margin/HBox/MusicToggleButton");
        _sfxToggleButton = GetNode<Button>("TopBar/Margin/HBox/SfxToggleButton");
        _statusBanner = GetNode<Label>("TopBar/Margin/HBox/StatusBanner");
        _deckCountLabel = GetNode<Label>("TopBar/Margin/HBox/DeckCountLabel");
        _dealerScoreLabel = GetNode<Label>("DealerArea/VBox/DealerScoreLabel");
        _dealerCardsArea = GetNode<Control>("DealerArea/VBox/DealerCardsArea");

        _bettingControls = GetNode<HBoxContainer>("ActionBar/Margin/HBox/BettingControls");
        _turnControls = GetNode<HBoxContainer>("ActionBar/Margin/HBox/TurnControls");
        _roundOverControls = GetNode<HBoxContainer>("ActionBar/Margin/HBox/RoundOverControls");
        _selectedSeatLabel = GetNode<Label>("ActionBar/Margin/HBox/BettingControls/SelectedSeatLabel");
        _turnWaitLabel = GetNode<Label>("ActionBar/Margin/HBox/TurnControls/TurnWaitLabel");
        _dealButton = GetNode<Button>("ActionBar/Margin/HBox/BettingControls/DealButton");
        _clearBetButton = GetNode<Button>("ActionBar/Margin/HBox/BettingControls/ClearBetButton");
        _hitButton = GetNode<Button>("ActionBar/Margin/HBox/TurnControls/HitButton");
        _standButton = GetNode<Button>("ActionBar/Margin/HBox/TurnControls/StandButton");
        _splitButton = GetNode<Button>("ActionBar/Margin/HBox/TurnControls/SplitButton");
        _nextRoundButton = GetNode<Button>("ActionBar/Margin/HBox/RoundOverControls/NextRoundButton");

        _joinModal = GetNode<PanelContainer>("JoinSeatModal");
        _joinModalTitle = GetNode<Label>("JoinSeatModal/Margin/VBox/TitleLabel");
        _nameInput = GetNode<LineEdit>("JoinSeatModal/Margin/VBox/NameInput");
        _moneyInput = GetNode<SpinBox>("JoinSeatModal/Margin/VBox/MoneyInput");
        _confirmJoinButton = GetNode<Button>("JoinSeatModal/Margin/VBox/ButtonsRow/ConfirmButton");
        _cancelJoinButton = GetNode<Button>("JoinSeatModal/Margin/VBox/ButtonsRow/CancelButton");

        for (int i = 0; i < TableController.SeatCount; i++)
        {
            SeatView seat = GetNode<SeatView>($"SeatsLayer/Seat{i}");
            seat.Configure(i);
            seat.JoinRequested += OnSeatJoinRequested;
            seat.LeaveRequested += OnSeatLeaveRequested;
            seat.SeatSelected += OnSeatSelected;
            _seatViews.Add(seat);
        }

        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip10", 10);
        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip25", 25);
        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip50", 50);
        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip100", 100);
        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip500", 500);

        if (_backToMenuButton is not null)
        {
            _backToMenuButton.Pressed += OnBackToMenuPressed;
        }
        _viewSelector.ItemSelected += OnViewSelectorItemSelected;
        _musicToggleButton.Pressed += OnMusicTogglePressed;
        _sfxToggleButton.Pressed += OnSfxTogglePressed;

        _clearBetButton.Pressed += OnClearBetPressed;
        _dealButton.Pressed += OnDealPressed;
        _hitButton.Pressed += OnHitPressed;
        _standButton.Pressed += OnStandPressed;
        _splitButton.Pressed += OnSplitPressed;
        _nextRoundButton.Pressed += OnNextRoundPressed;

        _confirmJoinButton.Pressed += OnConfirmJoinPressed;
        _cancelJoinButton.Pressed += () =>
        {
            _audio.PlayClick();
            _joinModal.Visible = false;
        };

        _controller.StateChanged += RefreshView;

        // Detect whether we entered from TCP Multiplayer (Host / Client) or Local Play
        _network = GameSession.Instance?.Network;
        _isNetworkHost = _network is not null && _network.IsHost;
        _isNetworkClient = _network is not null && _network.IsClient;

        if (_isNetworkHost && _network is not null)
        {
            _viewSelector.Visible = false;
            _viewedSeatIndex = _network.LocalSeatIndex >= 0 ? _network.LocalSeatIndex : 0;
            _selectedSeatForBet = _viewedSeatIndex;
            _network.Disconnected += OnNetworkDisconnected;
            _network.BindHostController(_controller);
            RefreshView();
        }
        else if (_isNetworkClient && _network is not null)
        {
            _viewSelector.Visible = false;
            _viewedSeatIndex = _network.LocalSeatIndex >= 0 ? _network.LocalSeatIndex : 0;
            _selectedSeatForBet = _viewedSeatIndex;
            _network.SnapshotReceived += OnSnapshotReceived;
            _network.Disconnected += OnNetworkDisconnected;

            if (_network.LatestSnapshot is not null)
            {
                OnSnapshotReceived(_network.LatestSnapshot);
            }
            else
            {
                _statusBanner.Text = "Conectado al Host. Esperando estado de la mesa...";
                _dealButton.Visible = false;
                _nextRoundButton.Visible = false;
            }
        }
        else
        {
            // Local play mode
            _controller.SitPlayer(2, "Jugador 1", 1000);
            _viewedSeatIndex = HostViewIndex;
            _selectedSeatForBet = 2;
            RefreshView();
        }
    }

    public override void _ExitTree()
    {
        _controller.StateChanged -= RefreshView;

        if (_network is not null)
        {
            if (_isNetworkHost)
            {
                _network.UnbindHostController();
            }
            _network.SnapshotReceived -= OnSnapshotReceived;
            _network.Disconnected -= OnNetworkDisconnected;
        }
    }

    public void SetIndividualView(int seatIndex)
    {
        if (seatIndex >= 0 && seatIndex < TableController.SeatCount)
        {
            _viewedSeatIndex = seatIndex;
            _selectedSeatForBet = seatIndex;
        }
        else
        {
            _viewedSeatIndex = HostViewIndex;
        }

        RefreshView();
    }

    private void BindChipButton(string nodePath, int chipValue)
    {
        TextureButton btn = GetNode<TextureButton>(nodePath);
        btn.PivotOffset = btn.CustomMinimumSize * 0.5f;

        btn.MouseEntered += () =>
        {
            Tween t = btn.CreateTween();
            t.TweenProperty(btn, "scale", new Vector2(1.13f, 1.13f), 0.10f)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        };
        btn.MouseExited += () =>
        {
            Tween t = btn.CreateTween();
            t.TweenProperty(btn, "scale", Vector2.One, 0.12f)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        };
        btn.Pressed += () =>
        {
            Tween t = btn.CreateTween();
            t.TweenProperty(btn, "scale", new Vector2(0.92f, 0.92f), 0.06f);
            t.TweenProperty(btn, "scale", new Vector2(1.10f, 1.10f), 0.10f)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            _audio.PlayChip();

            if (_isNetworkClient && _network is not null)
            {
                _network.SendBetChip(chipValue);
            }
            else
            {
                _controller.AddBetChip(GetControlledBetSeat(), chipValue);
            }
        };
    }

    private void OnBackToMenuPressed()
    {
        _audio.PlayClick();
        GameSession.Instance?.Leave();
        GetTree().ChangeSceneToFile(TitleScenePath);
    }

    private void OnNetworkDisconnected(string reason)
    {
        GameSession.Instance?.Leave();
        GetTree().ChangeSceneToFile(TitleScenePath);
    }

    private void OnClearBetPressed()
    {
        _audio.PlayClick();
        if (_isNetworkClient && _network is not null)
        {
            _network.SendClearBet();
        }
        else
        {
            _controller.ClearBet(GetControlledBetSeat());
        }
    }

    private void OnDealPressed()
    {
        if (_isNetworkClient)
        {
            return;
        }
        _audio.PlayCard();
        _controller.StartRound();
    }

    private void OnNextRoundPressed()
    {
        if (_isNetworkClient)
        {
            return;
        }
        _audio.PlayClick();
        _controller.ResetForNextRound();
    }

    private void OnMusicTogglePressed()
    {
        bool musicOn = _audio.ToggleMusic();
        _musicToggleButton.Text = musicOn ? "Música: ON" : "Música: OFF";
        _audio.PlayClick();
    }

    private void OnSfxTogglePressed()
    {
        bool sfxOn = _audio.ToggleSfx();
        _sfxToggleButton.Text = sfxOn ? "SFX: ON" : "SFX: OFF";
        if (sfxOn)
        {
            _audio.PlayClick();
        }
    }

    private void OnViewSelectorItemSelected(long itemIndex)
    {
        if (_updatingViewSelector || _isNetworkHost || _isNetworkClient)
        {
            return;
        }

        _audio.PlayClick();
        int seatId = _viewSelector.GetItemId((int)itemIndex);
        SetIndividualView(seatId);
    }

    private void OnSeatJoinRequested(int seatIndex)
    {
        if (_isNetworkHost || _isNetworkClient)
        {
            return;
        }

        if (_controller.Phase != TablePhase.Betting)
        {
            return;
        }

        _audio.PlayClick();
        _pendingJoinSeat = seatIndex;
        _joinModalTitle.Text = $"Sentarse en Asiento {seatIndex + 1}";
        _nameInput.Text = $"Jugador {seatIndex + 1}";
        _moneyInput.Value = 1000;
        _joinModal.Visible = true;
        _nameInput.GrabFocus();
    }

    private void OnConfirmJoinPressed()
    {
        if (_pendingJoinSeat < 0)
        {
            return;
        }

        string name = _nameInput.Text.Trim();
        int money = (int)_moneyInput.Value;
        _joinModal.Visible = false;

        if (_controller.SitPlayer(_pendingJoinSeat, name, money))
        {
            _audio.PlaySeatJoin();
            _selectedSeatForBet = _pendingJoinSeat;
            if (_viewedSeatIndex != HostViewIndex)
            {
                _viewedSeatIndex = _pendingJoinSeat;
            }
            RefreshView();
        }

        _pendingJoinSeat = -1;
    }

    private void OnSeatLeaveRequested(int seatIndex)
    {
        if (_isNetworkHost || _isNetworkClient)
        {
            OnBackToMenuPressed();
            return;
        }

        if (_viewedSeatIndex != HostViewIndex && seatIndex != _viewedSeatIndex)
        {
            return;
        }

        _audio.PlayClick();
        _controller.LeaveSeat(seatIndex);
        if (_viewedSeatIndex == seatIndex)
        {
            _viewedSeatIndex = HostViewIndex;
        }
        if (_selectedSeatForBet == seatIndex)
        {
            _selectedSeatForBet = FindFirstOccupiedSeat();
        }
        RefreshView();
    }

    private void OnSeatSelected(int seatIndex)
    {
        if (_isNetworkHost || _isNetworkClient)
        {
            return;
        }

        if (_controller.Phase == TablePhase.Betting && _controller.Seats[seatIndex].IsOccupied)
        {
            if (_viewedSeatIndex != HostViewIndex && seatIndex != _viewedSeatIndex)
            {
                return;
            }

            _audio.PlayClick();
            _selectedSeatForBet = seatIndex;
            RefreshView();
        }
    }

    private void OnHitPressed()
    {
        if (_isNetworkClient && _network is not null)
        {
            _audio.PlayCard();
            _network.SendHit();
            return;
        }

        if (!CanControlActiveTurn())
        {
            return;
        }

        _audio.PlayCard();
        _controller.Hit();
    }

    private void OnStandPressed()
    {
        if (_isNetworkClient && _network is not null)
        {
            _audio.PlayClick();
            _network.SendStand();
            return;
        }

        if (!CanControlActiveTurn())
        {
            return;
        }

        _audio.PlayClick();
        _controller.Stand();
    }

    private void OnSplitPressed()
    {
        if (_isNetworkClient && _network is not null)
        {
            _audio.PlayCard();
            _network.SendSplit();
            return;
        }

        if (!CanControlActiveTurn())
        {
            return;
        }

        _audio.PlayCard();
        _controller.Split();
    }

    private int GetControlledBetSeat()
    {
        return _viewedSeatIndex != HostViewIndex ? _viewedSeatIndex : _selectedSeatForBet;
    }

    private bool CanControlActiveTurn()
    {
        if (_controller.Phase != TablePhase.PlayerTurns)
        {
            return false;
        }

        return _viewedSeatIndex == HostViewIndex || _controller.ActiveSeatIndex == _viewedSeatIndex;
    }

    private int FindFirstOccupiedSeat()
    {
        for (int i = 0; i < _controller.Seats.Count; i++)
        {
            if (_controller.Seats[i].IsOccupied)
            {
                return i;
            }
        }
        return -1;
    }

    // =========================================================================
    // CLIENT NETWORK RENDERING (renders TableSnapshotDto received from Host)
    // =========================================================================
    private void OnSnapshotReceived(TableSnapshotDto snapshot)
    {
        _latestClientSnapshot = snapshot;

        if (_lastPhase != TablePhase.RoundOver && snapshot.Phase == TablePhase.RoundOver)
        {
            PlaySnapshotOutcomeSfx(snapshot);
        }
        _lastPhase = snapshot.Phase;

        _statusBanner.Text = snapshot.StatusMessage;
        _deckCountLabel.Text = $"Mazo: {snapshot.DeckCount} cartas";

        RenderDealerFromDto(snapshot.DealerCards, snapshot.Phase, snapshot.DealerHoleCardHidden);

        for (int i = 0; i < _seatViews.Count; i++)
        {
            SeatSnapshotDto? dto = i < snapshot.Seats.Count ? snapshot.Seats[i] : null;
            TableSeatState seatState = ConvertDtoToSeatState(i, dto);

            bool isActiveTurn = snapshot.Phase == TablePhase.PlayerTurns && snapshot.ActiveSeatIndex == i;
            bool isSelectedForBet = snapshot.Phase == TablePhase.Betting && _viewedSeatIndex == i;
            bool isLocalPlayer = _viewedSeatIndex == i;
            bool canControlSeat = isLocalPlayer;

            _seatViews[i].Render(seatState, snapshot.Phase, isActiveTurn, isSelectedForBet, isLocalPlayer, canControlSeat);
        }

        UpdateClientActionBar(snapshot);
    }

    private TableSeatState ConvertDtoToSeatState(int seatIndex, SeatSnapshotDto? dto)
    {
        TableSeatState seat = new(seatIndex);
        if (dto is null || !dto.IsOccupied)
        {
            return seat;
        }

        seat.Player = new Player(dto.PlayerName, dto.Money);
        seat.IsRemote = seatIndex != _viewedSeatIndex;
        seat.PendingBet = dto.PendingBet;
        seat.ActiveHandIndex = dto.ActiveHandIndex;
        seat.IsParticipatingInRound = dto.IsParticipatingInRound;

        foreach (List<CardDto> cardList in dto.Hands)
        {
            Hand hand = new();
            foreach (CardDto c in cardList)
            {
                hand.Cards.Add(new Card(c.Suit, c.Rank));
            }
            seat.Hands.Add(hand);
        }

        seat.HandBets.AddRange(dto.HandBets);

        foreach (OutcomeDto? o in dto.HandOutcomes)
        {
            seat.HandOutcomes.Add(o is null
                ? null
                : new RoundSettlement(o.Outcome, o.Payout, o.Label));
        }

        return seat;
    }

    private void RenderDealerFromDto(List<CardDto> dealerCards, TablePhase phase, bool holeCardHidden)
    {
        foreach (Node child in _dealerCardsArea.GetChildren())
        {
            child.QueueFree();
        }

        if (phase == TablePhase.Betting || dealerCards.Count == 0)
        {
            _dealerScoreLabel.Text = "DEALER";
            _lastDealerCardCount = 0;
            _wasDealerHoleCardHidden = false;
            return;
        }

        Hand tempHand = new();
        foreach (CardDto dto in dealerCards)
        {
            tempHand.Cards.Add(new Card(dto.Suit, dto.Rank));
        }

        if (holeCardHidden && tempHand.Cards.Count >= 1)
        {
            _dealerScoreLabel.Text = $"DEALER — Muestra: {tempHand.Cards[0].GetBlackjackValue()}";
        }
        else
        {
            _dealerScoreLabel.Text = $"DEALER — Total: {tempHand.GetBlackJackValue()}";
        }

        RenderDealerCardsVisual(tempHand, holeCardHidden);
    }

    private void UpdateClientActionBar(TableSnapshotDto snapshot)
    {
        _bettingControls.Visible = snapshot.Phase == TablePhase.Betting;
        _turnControls.Visible = snapshot.Phase == TablePhase.PlayerTurns;
        _roundOverControls.Visible = snapshot.Phase == TablePhase.RoundOver;

        SeatSnapshotDto? mySeat = _viewedSeatIndex >= 0 && _viewedSeatIndex < snapshot.Seats.Count
            ? snapshot.Seats[_viewedSeatIndex]
            : null;

        if (snapshot.Phase == TablePhase.Betting)
        {
            _dealButton.Visible = false;
            if (mySeat is not null && mySeat.IsOccupied)
            {
                _selectedSeatLabel.Text = $"Tu apuesta: {mySeat.PlayerName} (Asiento {_viewedSeatIndex + 1})";
                _clearBetButton.Disabled = mySeat.PendingBet <= 0;
            }
            else
            {
                _selectedSeatLabel.Text = "Esperando asiento del Host...";
                _clearBetButton.Disabled = true;
            }
        }
        else if (snapshot.Phase == TablePhase.PlayerTurns)
        {
            bool myTurn = snapshot.ActiveSeatIndex == _viewedSeatIndex;
            _hitButton.Visible = myTurn;
            _standButton.Visible = myTurn;
            _splitButton.Visible = myTurn;
            _turnWaitLabel.Visible = !myTurn;

            if (myTurn)
            {
                _splitButton.Disabled = !snapshot.CanSplitActiveHand;
            }
            else
            {
                string activeName = snapshot.ActiveSeatIndex >= 0 && snapshot.ActiveSeatIndex < snapshot.Seats.Count
                    ? snapshot.Seats[snapshot.ActiveSeatIndex].PlayerName
                    : "otro jugador";
                _turnWaitLabel.Text = $"Esperando turno de {activeName}...";
            }
        }
        else if (snapshot.Phase == TablePhase.RoundOver)
        {
            _nextRoundButton.Visible = false;
        }
    }

    private void PlaySnapshotOutcomeSfx(TableSnapshotDto snapshot)
    {
        if (_viewedSeatIndex < 0 || _viewedSeatIndex >= snapshot.Seats.Count)
        {
            return;
        }

        SeatSnapshotDto seat = snapshot.Seats[_viewedSeatIndex];
        if (!seat.IsParticipatingInRound)
        {
            return;
        }

        bool hasBlackjack = false, hasWin = false, hasPush = false, hasAny = false;
        foreach (OutcomeDto? o in seat.HandOutcomes)
        {
            if (o is null) continue;
            hasAny = true;
            if (o.Outcome == HandOutcome.NaturalBlackjack) hasBlackjack = true;
            else if (o.Outcome == HandOutcome.Win) hasWin = true;
            else if (o.Outcome == HandOutcome.Push) hasPush = true;
        }

        if (!hasAny) return;
        if (hasBlackjack) _audio.PlayBlackjack();
        else if (hasWin) _audio.PlayWin();
        else if (hasPush) _audio.PlayPush();
        else _audio.PlayLose();
    }

    // =========================================================================
    // HOST / LOCAL RENDERING (renders local TableController)
    // =========================================================================
    private void RefreshView()
    {
        if (_isNetworkClient)
        {
            if (_latestClientSnapshot is not null)
            {
                OnSnapshotReceived(_latestClientSnapshot);
            }
            return;
        }

        if (_lastPhase != TablePhase.RoundOver && _controller.Phase == TablePhase.RoundOver)
        {
            PlayRoundOutcomeSfx();
        }
        _lastPhase = _controller.Phase;

        if (!_isNetworkHost && _viewedSeatIndex != HostViewIndex && !_controller.Seats[_viewedSeatIndex].IsOccupied)
        {
            _viewedSeatIndex = HostViewIndex;
        }

        if (_viewedSeatIndex != HostViewIndex)
        {
            _selectedSeatForBet = _viewedSeatIndex;
        }
        else if (_selectedSeatForBet < 0 || !_controller.Seats[_selectedSeatForBet].IsOccupied)
        {
            _selectedSeatForBet = FindFirstOccupiedSeat();
        }

        if (!_isNetworkHost)
        {
            SyncViewSelector();
        }

        _statusBanner.Text = _controller.StatusMessage;
        _deckCountLabel.Text = $"Mazo: {_controller.Deck.Cards.Count} cartas";

        RenderDealer();

        for (int i = 0; i < _seatViews.Count; i++)
        {
            bool isActiveTurn = _controller.Phase == TablePhase.PlayerTurns && _controller.ActiveSeatIndex == i;
            bool isSelectedForBet = _controller.Phase == TablePhase.Betting && _selectedSeatForBet == i;
            bool isLocalPlayer = _viewedSeatIndex == i;
            bool canControlSeat = _isNetworkHost
                ? isLocalPlayer
                : (_viewedSeatIndex == HostViewIndex || isLocalPlayer);
            _seatViews[i].Render(_controller.Seats[i], _controller.Phase, isActiveTurn, isSelectedForBet, isLocalPlayer, canControlSeat);
        }

        UpdateActionBar();
    }

    private void PlayRoundOutcomeSfx()
    {
        bool hasBlackjack = false;
        bool hasWin = false;
        bool hasPush = false;
        bool hasAnyOutcome = false;

        int start = _viewedSeatIndex >= 0 ? _viewedSeatIndex : 0;
        int end = _viewedSeatIndex >= 0 ? _viewedSeatIndex : _controller.Seats.Count - 1;

        for (int i = start; i <= end; i++)
        {
            TableSeatState seat = _controller.Seats[i];
            if (!seat.IsParticipatingInRound)
            {
                continue;
            }

            foreach (RoundSettlement? settlement in seat.HandOutcomes)
            {
                if (!settlement.HasValue)
                {
                    continue;
                }

                hasAnyOutcome = true;
                switch (settlement.Value.Outcome)
                {
                    case HandOutcome.NaturalBlackjack:
                        hasBlackjack = true;
                        break;
                    case HandOutcome.Win:
                        hasWin = true;
                        break;
                    case HandOutcome.Push:
                        hasPush = true;
                        break;
                }
            }
        }

        if (!hasAnyOutcome)
        {
            return;
        }

        if (hasBlackjack) _audio.PlayBlackjack();
        else if (hasWin) _audio.PlayWin();
        else if (hasPush) _audio.PlayPush();
        else _audio.PlayLose();
    }

    private void SyncViewSelector()
    {
        _updatingViewSelector = true;
        _viewSelector.Clear();
        _viewSelector.AddItem("Vista: Mesa Completa (Host)", HostViewIndex);

        int selectedIdx = 0;
        for (int i = 0; i < _controller.Seats.Count; i++)
        {
            TableSeatState seat = _controller.Seats[i];
            if (seat.IsOccupied && seat.Player is not null)
            {
                _viewSelector.AddItem($"Vista: {seat.Player.Name} (Asiento {i + 1})", i);
                if (_viewedSeatIndex == i)
                {
                    selectedIdx = _viewSelector.ItemCount - 1;
                }
            }
        }

        _viewSelector.Select(selectedIdx);
        _updatingViewSelector = false;
    }

    private void RenderDealer()
    {
        foreach (Node child in _dealerCardsArea.GetChildren())
        {
            child.QueueFree();
        }

        Hand dealerHand = _controller.Dealer.Hand;
        if (_controller.Phase == TablePhase.Betting || dealerHand.Cards.Count == 0)
        {
            _dealerScoreLabel.Text = "DEALER";
            _lastDealerCardCount = 0;
            _wasDealerHoleCardHidden = false;
            return;
        }

        if (_controller.DealerHoleCardHidden && dealerHand.Cards.Count >= 1)
        {
            _dealerScoreLabel.Text = $"DEALER — Muestra: {dealerHand.Cards[0].GetBlackjackValue()}";
        }
        else
        {
            _dealerScoreLabel.Text = $"DEALER — Total: {dealerHand.GetBlackJackValue()}";
        }

        RenderDealerCardsVisual(dealerHand, _controller.DealerHoleCardHidden);
    }

    private void RenderDealerCardsVisual(Hand dealerHand, bool holeCardHidden)
    {
        float cardW = 84f;
        float cardH = cardW * (224f / 160f);
        float step = 34f;
        float totalW = cardW + (dealerHand.Cards.Count - 1) * step;
        float areaW = Math.Max(320f, _dealerCardsArea.Size.X);
        float startX = Math.Max(0f, (areaW - totalW) * 0.5f);

        bool animateNewest = dealerHand.Cards.Count > _lastDealerCardCount;
        bool holeJustRevealed = _wasDealerHoleCardHidden && !holeCardHidden;

        for (int i = 0; i < dealerHand.Cards.Count; i++)
        {
            bool hideCard = holeCardHidden && i == 1;
            CardView cardView = _cardScene.Instantiate<CardView>();
            cardView.CustomMinimumSize = new Vector2(cardW, cardH);
            cardView.Size = new Vector2(cardW, cardH);
            cardView.Position = new Vector2(startX + i * step, 4f);
            _dealerCardsArea.AddChild(cardView);

            float fanAngle = (i - (dealerHand.Cards.Count - 1) * 0.5f) * 2.5f;
            bool isNew = animateNewest && i >= _lastDealerCardCount;

            if (holeJustRevealed && i == 1)
            {
                cardView.SetCard(dealerHand.Cards[i], faceDown: true, animateDeal: false, fanAngleDegrees: fanAngle);
                cardView.FlipToCard(dealerHand.Cards[i]);
            }
            else
            {
                cardView.SetCard(dealerHand.Cards[i], faceDown: hideCard, animateDeal: isNew, fanAngleDegrees: fanAngle);
            }
        }

        _lastDealerCardCount = dealerHand.Cards.Count;
        _wasDealerHoleCardHidden = holeCardHidden;
    }

    private void UpdateActionBar()
    {
        _bettingControls.Visible = _controller.Phase == TablePhase.Betting;
        _turnControls.Visible = _controller.Phase == TablePhase.PlayerTurns;
        _roundOverControls.Visible = _controller.Phase == TablePhase.RoundOver;

        if (_controller.Phase == TablePhase.Betting)
        {
            _dealButton.Visible = true;
            int betSeat = GetControlledBetSeat();
            if (betSeat >= 0 && _controller.Seats[betSeat].Player is Player selectedPlayer)
            {
                string prefix = _viewedSeatIndex == betSeat ? "Tu apuesta:" : "Apostando:";
                _selectedSeatLabel.Text = $"{prefix} {selectedPlayer.Name} (Asiento {betSeat + 1})";
                _clearBetButton.Disabled = _controller.Seats[betSeat].PendingBet <= 0;
            }
            else
            {
                _selectedSeatLabel.Text = "Siéntate en un asiento para apostar";
                _clearBetButton.Disabled = true;
            }

            _dealButton.Disabled = !_controller.CanStartRound();
        }
        else if (_controller.Phase == TablePhase.PlayerTurns)
        {
            bool canAct = CanControlActiveTurn();
            _hitButton.Visible = canAct;
            _standButton.Visible = canAct;
            _splitButton.Visible = canAct;
            _turnWaitLabel.Visible = !canAct;

            if (canAct)
            {
                _splitButton.Disabled = !_controller.CanSplitActiveHand();
            }
            else
            {
                string activeName = (_controller.ActiveSeatIndex >= 0 && _controller.ActiveSeatIndex < _controller.Seats.Count ? _controller.Seats[_controller.ActiveSeatIndex].Player?.Name : null) ?? "otro jugador";
                _turnWaitLabel.Text = $"Esperando turno de {activeName}...";
            }
        }
        else if (_controller.Phase == TablePhase.RoundOver)
        {
            _nextRoundButton.Visible = true;
        }
    }
}