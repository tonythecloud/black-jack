using System;
using System.Collections.Generic;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Main 2D Socket Jack 21 table scene controller connecting Godot UI controls and the 5 SeatView nodes
/// to the pure C# TableController (which wraps src/Datacomm/BlackJack.Core).
/// Supports individual per-player views, gold occupied seats, looping casino lounge music, and SFX.
/// </summary>
public partial class MainTable : Control
{
    public const int HostViewIndex = -1;

    private readonly TableController _controller = new();
    private readonly List<SeatView> _seatViews = [];

    private PackedScene _cardScene = null!;
    private AudioManager _audio = null!;

    private Button _backToMenuButton = null!;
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

    private int _viewedSeatIndex = 2;
    private int _selectedSeatForBet = 2;
    private int _pendingJoinSeat = -1;
    private int _lastDealerCardCount;
    private bool _wasDealerHoleCardHidden;
    private TablePhase _lastPhase = TablePhase.Betting;
    private bool _updatingViewSelector;

    /// <summary>
    /// Seat index for the active individual player view (0..4), or HostViewIndex (-1) for full-table control.
    /// A network client can call SetIndividualView(assignedSeatIndex) when connecting over TCP sockets.
    /// </summary>
    public int ViewedSeatIndex => _viewedSeatIndex;

    public override void _Ready()
    {
        _cardScene = ResourceLoader.Load<PackedScene>("res://scenes/CardView.tscn");

        _audio = new AudioManager { Name = "AudioManager" };
        AddChild(_audio);

        _backToMenuButton = GetNode<Button>("TopBar/Margin/HBox/BackToMenuButton");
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

        // Bind the 5 seats arranged in the casino semicircle
        Control seatsLayer = GetNode<Control>("SeatsLayer");
        for (int i = 0; i < TableController.SeatCount; i++)
        {
            SeatView seatView = seatsLayer.GetNode<SeatView>($"Seat{i}");
            seatView.Configure(i);
            seatView.JoinRequested += OnSeatJoinRequested;
            seatView.LeaveRequested += OnSeatLeaveRequested;
            seatView.SeatSelected += OnSeatSelected;
            _seatViews.Add(seatView);
        }

        // Bind poker chip buttons
        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip10", 10);
        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip25", 25);
        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip50", 50);
        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip100", 100);
        BindChipButton("ActionBar/Margin/HBox/BettingControls/Chip500", 500);

        _viewSelector.ItemSelected += OnViewSelectorItemSelected;
        _backToMenuButton.Pressed += OnBackToMenuPressed;
        _musicToggleButton.Pressed += OnMusicTogglePressed;
        _sfxToggleButton.Pressed += OnSfxTogglePressed;

        _clearBetButton.Pressed += () =>
        {
            _audio.PlayClick();
            _controller.ClearBet(GetControlledBetSeat());
        };
        _dealButton.Pressed += () =>
        {
            _audio.PlayCard();
            _controller.StartRound();
        };
        _hitButton.Pressed += OnHitPressed;
        _standButton.Pressed += OnStandPressed;
        _splitButton.Pressed += OnSplitPressed;
        _nextRoundButton.Pressed += () =>
        {
            _audio.PlayClick();
            _controller.ResetForNextRound();
        };

        _confirmJoinButton.Pressed += OnConfirmJoinPressed;
        _cancelJoinButton.Pressed += () =>
        {
            _audio.PlayClick();
            _joinModal.Visible = false;
        };
        _nameInput.TextSubmitted += _ => OnConfirmJoinPressed();

        _controller.StateChanged += RefreshView;

        // Pre-seat center seat (Seat 3 / index 2) and start in its individual player view
        _controller.SitPlayer(2, "Jugador 1", TableController.DefaultStartingMoney);
        _viewedSeatIndex = 2;
        _selectedSeatForBet = 2;
        RefreshView();
    }

    /// <summary>
    /// Switches the UI to an individual player's perspective (seatIndex 0..4) or HostViewIndex (-1).
    /// </summary>
    public void SetIndividualView(int seatIndex)
    {
        if (seatIndex >= 0 && seatIndex < TableController.SeatCount && _controller.Seats[seatIndex].IsOccupied)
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
            _controller.AddBetChip(GetControlledBetSeat(), chipValue);
        };
    }

    private void OnBackToMenuPressed()
    {
        _audio.PlayClick();
        GameSession.Instance?.Leave();
        GetTree().ChangeSceneToFile("res://scenes/title/TitleScreen.tscn");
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
        if (_updatingViewSelector)
        {
            return;
        }

        _audio.PlayClick();
        int seatId = _viewSelector.GetItemId((int)itemIndex);
        SetIndividualView(seatId);
    }

    private void OnHitPressed()
    {
        if (CanControlActiveTurn())
        {
            _audio.PlayCard();
            _controller.Hit();
        }
    }

    private void OnStandPressed()
    {
        if (CanControlActiveTurn())
        {
            _audio.PlayClick();
            _controller.Stand();
        }
    }

    private void OnSplitPressed()
    {
        if (CanControlActiveTurn())
        {
            _audio.PlayCard();
            _controller.Split();
        }
    }

    private void OnSeatJoinRequested(int seatIndex)
    {
        if (_controller.Phase != TablePhase.Betting)
        {
            return;
        }

        _audio.PlayClick();
        _pendingJoinSeat = seatIndex;
        _joinModalTitle.Text = $"Sentarse en Asiento {seatIndex + 1}";
        _nameInput.Text = $"Jugador {seatIndex + 1}";
        _moneyInput.Value = TableController.DefaultStartingMoney;
        _joinModal.Visible = true;
        _nameInput.GrabFocus();
        _nameInput.SelectAll();
    }

    private void OnConfirmJoinPressed()
    {
        if (_pendingJoinSeat < 0)
        {
            return;
        }

        string name = _nameInput.Text;
        int money = (int)_moneyInput.Value;
        if (_controller.SitPlayer(_pendingJoinSeat, name, money))
        {
            _audio.PlaySeatJoin();
            _viewedSeatIndex = _pendingJoinSeat;
            _selectedSeatForBet = _pendingJoinSeat;
        }

        _pendingJoinSeat = -1;
        _joinModal.Visible = false;
        RefreshView();
    }

    private void OnSeatLeaveRequested(int seatIndex)
    {
        if (_viewedSeatIndex != HostViewIndex && _viewedSeatIndex != seatIndex)
        {
            return;
        }

        _audio.PlayClick();
        _controller.LeaveSeat(seatIndex);
        if (_viewedSeatIndex == seatIndex)
        {
            int nextOccupied = FindFirstOccupiedSeat();
            _viewedSeatIndex = nextOccupied >= 0 ? nextOccupied : HostViewIndex;
        }

        if (_selectedSeatForBet == seatIndex)
        {
            _selectedSeatForBet = FindFirstOccupiedSeat();
        }
        RefreshView();
    }

    private void OnSeatSelected(int seatIndex)
    {
        if (_controller.Phase != TablePhase.Betting)
        {
            return;
        }

        // In individual player view, players can only bet on their own seat
        if (_viewedSeatIndex != HostViewIndex && seatIndex != _viewedSeatIndex)
        {
            return;
        }

        if (_controller.Seats[seatIndex].IsOccupied)
        {
            _audio.PlayClick();
            _selectedSeatForBet = seatIndex;
            RefreshView();
        }
    }

    private void RefreshView()
    {
        if (_controller.Phase == TablePhase.RoundOver && _lastPhase != TablePhase.RoundOver)
        {
            PlayRoundOutcomeSfx();
        }
        _lastPhase = _controller.Phase;

        if (_viewedSeatIndex >= 0 && !_controller.Seats[_viewedSeatIndex].IsOccupied)
        {
            int nextOccupied = FindFirstOccupiedSeat();
            _viewedSeatIndex = nextOccupied >= 0 ? nextOccupied : HostViewIndex;
        }

        if (_viewedSeatIndex >= 0)
        {
            _selectedSeatForBet = _viewedSeatIndex;
        }
        else if (_selectedSeatForBet < 0 || !_controller.Seats[_selectedSeatForBet].IsOccupied)
        {
            _selectedSeatForBet = FindFirstOccupiedSeat();
        }

        SyncViewSelector();
        _statusBanner.Text = _controller.StatusMessage;
        _deckCountLabel.Text = $"Mazo: {_controller.Deck.Cards.Count} cartas";

        RenderDealer();

        for (int i = 0; i < _seatViews.Count; i++)
        {
            bool isActiveTurn = _controller.Phase == TablePhase.PlayerTurns && _controller.ActiveSeatIndex == i;
            bool isSelectedForBet = _controller.Phase == TablePhase.Betting && _selectedSeatForBet == i;
            bool isLocalPlayer = _viewedSeatIndex == i;
            bool canControlSeat = _viewedSeatIndex == HostViewIndex || isLocalPlayer;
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

            foreach (RoundSettlement settlement in seat.HandOutcomes)
            {
                hasAnyOutcome = true;
                switch (settlement.Outcome)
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

        if (hasBlackjack)
        {
            _audio.PlayBlackjack();
        }
        else if (hasWin)
        {
            _audio.PlayWin();
        }
        else if (hasPush)
        {
            _audio.PlayPush();
        }
        else
        {
            _audio.PlayLose();
        }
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

        float cardW = 84f;
        float cardH = cardW * (224f / 160f);
        float step = 34f;
        float totalW = cardW + (dealerHand.Cards.Count - 1) * step;
        float areaW = Math.Max(320f, _dealerCardsArea.Size.X);
        float startX = Math.Max(0f, (areaW - totalW) * 0.5f);

        bool animateNewest = dealerHand.Cards.Count > _lastDealerCardCount;
        bool holeJustRevealed = _wasDealerHoleCardHidden && !_controller.DealerHoleCardHidden;

        for (int i = 0; i < dealerHand.Cards.Count; i++)
        {
            bool hideCard = _controller.DealerHoleCardHidden && i == 1;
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
        _wasDealerHoleCardHidden = _controller.DealerHoleCardHidden;
    }

    private void UpdateActionBar()
    {
        _bettingControls.Visible = _controller.Phase == TablePhase.Betting;
        _turnControls.Visible = _controller.Phase == TablePhase.PlayerTurns;
        _roundOverControls.Visible = _controller.Phase == TablePhase.RoundOver;

        if (_controller.Phase == TablePhase.Betting)
        {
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
            else if (_controller.ActiveSeatIndex >= 0 && _controller.Seats[_controller.ActiveSeatIndex].Player is Player activePlayer)
            {
                _turnWaitLabel.Text = $"Esperando turno de {activePlayer.Name} (Asiento {_controller.ActiveSeatIndex + 1})...";
            }
            else
            {
                _turnWaitLabel.Text = "Esperando el turno de otro jugador...";
            }
        }
    }

    private int GetControlledBetSeat()
    {
        return _viewedSeatIndex >= 0 ? _viewedSeatIndex : _selectedSeatForBet;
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
}
