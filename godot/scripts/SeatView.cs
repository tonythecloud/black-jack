using System;
using System.Collections.Generic;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Visual 2D seat widget representing one of the 5 player seats around the casino table.
/// Features a circular medallion when empty, a smoked-glass VIP card when occupied,
/// a live circular betting spot with casino chip stack during betting, fanned cards with shadows,
/// a pulsing gold turn aura, win particles, and floating payout callouts.
/// </summary>
public partial class SeatView : Control
{
    [Signal]
    public delegate void JoinRequestedEventHandler(int seatIndex);

    [Signal]
    public delegate void LeaveRequestedEventHandler(int seatIndex);

    [Signal]
    public delegate void SeatSelectedEventHandler(int seatIndex);

    private static readonly Dictionary<string, Texture2D> ChipTextureCache = new();

    private PackedScene _cardScene = null!;

    private Button _emptyButton = null!;
    private PanelContainer _occupiedPanel = null!;
    private Label _nameLabel = null!;
    private Label _moneyLabel = null!;
    private Button _leaveButton = null!;
    private Label _betLabel = null!;
    private PanelContainer _betSpot = null!;
    private TextureRect _chipIcon = null!;
    private Label _betSpotText = null!;
    private Control _cardsArea = null!;
    private PanelContainer _statusBadge = null!;
    private Label _statusLabel = null!;
    private CpuParticles2D? _winParticles;
    private Tween? _turnPulseTween;

    private int _seatIndex;
    private int _lastRenderedCardCount;
    private int _lastPendingBet;
    private bool _celebratedRound;

    public override void _Ready()
    {
        _cardScene = ResourceLoader.Load<PackedScene>("res://scenes/CardView.tscn");

        _emptyButton = GetNode<Button>("EmptySeatButton");
        _occupiedPanel = GetNode<PanelContainer>("OccupiedPanel");
        _nameLabel = GetNode<Label>("OccupiedPanel/Margin/VBox/HeaderPanel/HeaderRow/NameLabel");
        _moneyLabel = GetNode<Label>("OccupiedPanel/Margin/VBox/HeaderPanel/HeaderRow/MoneyLabel");
        _leaveButton = GetNode<Button>("OccupiedPanel/Margin/VBox/HeaderPanel/HeaderRow/LeaveButton");
        _betLabel = GetNode<Label>("OccupiedPanel/Margin/VBox/BetRow/BetLabel");
        _betSpot = GetNode<PanelContainer>("OccupiedPanel/Margin/VBox/CenterZone/BetSpot");
        _chipIcon = GetNode<TextureRect>("OccupiedPanel/Margin/VBox/CenterZone/BetSpot/BetSpotVBox/ChipIcon");
        _betSpotText = GetNode<Label>("OccupiedPanel/Margin/VBox/CenterZone/BetSpot/BetSpotVBox/BetSpotText");
        _cardsArea = GetNode<Control>("OccupiedPanel/Margin/VBox/CenterZone/CardsArea");
        _statusBadge = GetNode<PanelContainer>("OccupiedPanel/Margin/VBox/StatusBadge");
        _statusLabel = GetNode<Label>("OccupiedPanel/Margin/VBox/StatusBadge/StatusLabel");
        _winParticles = GetNodeOrNull<CpuParticles2D>("WinParticles");

        _betSpot.PivotOffset = new Vector2(48f, 48f);

        _emptyButton.Pressed += () => EmitSignal(SignalName.JoinRequested, _seatIndex);
        _leaveButton.Pressed += () => EmitSignal(SignalName.LeaveRequested, _seatIndex);
        _occupiedPanel.GuiInput += OnPanelGuiInput;
    }

    public void Configure(int seatIndex)
    {
        _seatIndex = seatIndex;
        if (_emptyButton is not null)
        {
            _emptyButton.Text = $"♠\n+ Sentarse\nAsiento {seatIndex + 1}";
        }
    }

    public void Render(
        TableSeatState state,
        TablePhase phase,
        bool isActiveTurn,
        bool isSelectedForBet,
        bool isLocalPlayer = false,
        bool canControlSeat = true)
    {
        _seatIndex = state.SeatIndex;

        if (!state.IsOccupied || state.Player is null)
        {
            _emptyButton.Visible = true;
            _occupiedPanel.Visible = false;
            _emptyButton.Text = $"♠\n+ Sentarse\nAsiento {state.SeatIndex + 1}";
            _emptyButton.Disabled = phase != TablePhase.Betting;
            _lastRenderedCardCount = 0;
            _lastPendingBet = 0;
            _celebratedRound = false;
            _turnPulseTween?.Kill();
            return;
        }

        _emptyButton.Visible = false;
        _occupiedPanel.Visible = true;

        string localTag = isLocalPlayer ? " [TÚ]" : "";
        string remoteTag = state.IsRemote ? " [RED]" : "";
        _nameLabel.Text = $"{state.Player.Name}{localTag}{remoteTag}";
        _moneyLabel.Text = $"${state.Player.Money}";
        _leaveButton.Visible = phase != TablePhase.PlayerTurns && canControlSeat;

        int displayedBet = phase == TablePhase.Betting
            ? state.PendingBet
            : SumList(state.HandBets);
        _betLabel.Text = displayedBet > 0 ? $"Apuesta: ${displayedBet}" : "Sin apuesta";

        ApplyPanelHighlight(isActiveTurn, isSelectedForBet, isLocalPlayer);
        RenderBetSpot(state, phase, displayedBet, isSelectedForBet);
        RenderCards(state);
        RenderStatus(state, phase, isActiveTurn, isSelectedForBet, isLocalPlayer, canControlSeat);
    }

    private void OnPanelGuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
        {
            EmitSignal(SignalName.SeatSelected, _seatIndex);
        }
    }

    private void RenderBetSpot(TableSeatState state, TablePhase phase, int displayedBet, bool isSelectedForBet)
    {
        bool hasCards = state.IsParticipatingInRound && state.Hands.Count > 0;
        _betSpot.Visible = !hasCards;

        if (hasCards)
        {
            _lastPendingBet = displayedBet;
            return;
        }

        bool hasBet = displayedBet > 0;
        StyleBoxFlat ringStyle = new()
        {
            BgColor = hasBet
                ? new Color(0.05f, 0.14f, 0.09f, 0.88f)
                : new Color(0.015f, 0.055f, 0.04f, 0.72f),
            BorderColor = hasBet
                ? new Color(1.0f, 0.88f, 0.35f, 0.98f)
                : isSelectedForBet
                    ? new Color(0.95f, 0.80f, 0.30f, 0.85f)
                    : new Color(0.80f, 0.66f, 0.24f, 0.45f),
            BorderWidthLeft = hasBet ? 3 : 2,
            BorderWidthTop = hasBet ? 3 : 2,
            BorderWidthRight = hasBet ? 3 : 2,
            BorderWidthBottom = hasBet ? 3 : 2,
            CornerRadiusTopLeft = 48,
            CornerRadiusTopRight = 48,
            CornerRadiusBottomLeft = 48,
            CornerRadiusBottomRight = 48,
            ShadowColor = hasBet
                ? new Color(1.0f, 0.84f, 0.22f, 0.40f)
                : new Color(0f, 0f, 0f, 0.40f),
            ShadowSize = hasBet ? 10 : 5
        };
        _betSpot.AddThemeStyleboxOverride("panel", ringStyle);

        if (hasBet)
        {
            _chipIcon.Visible = true;
            _chipIcon.Texture = LoadChipTexture(displayedBet);
            _betSpotText.Text = $"${displayedBet}";
            _betSpotText.AddThemeColorOverride("font_color", new Color(1.0f, 0.94f, 0.55f));
            _betSpotText.AddThemeFontSizeOverride("font_size", 14);

            if (displayedBet != _lastPendingBet)
            {
                _betSpot.Scale = new Vector2(0.86f, 0.86f);
                Tween pop = CreateTween();
                pop.TweenProperty(_betSpot, "scale", Vector2.One, 0.20f)
                    .SetTrans(Tween.TransitionType.Back)
                    .SetEase(Tween.EaseType.Out);
            }
        }
        else
        {
            _chipIcon.Visible = false;
            _betSpotText.Text = phase == TablePhase.Betting ? "♠\nAPOSTAR" : "♠\nESPERA";
            _betSpotText.AddThemeColorOverride("font_color", new Color(0.92f, 0.80f, 0.42f, 0.78f));
            _betSpotText.AddThemeFontSizeOverride("font_size", 12);
        }

        _lastPendingBet = displayedBet;
    }

    private static Texture2D LoadChipTexture(int betAmount)
    {
        string path = betAmount >= 500
            ? "res://assets/chips/chip_500.png"
            : betAmount >= 100
                ? "res://assets/chips/chip_100.png"
                : betAmount >= 50
                    ? "res://assets/chips/chip_50.png"
                    : betAmount >= 25
                        ? "res://assets/chips/chip_25.png"
                        : "res://assets/chips/chip_10.png";

        if (ChipTextureCache.TryGetValue(path, out Texture2D? cached))
        {
            return cached;
        }

        Texture2D tex = ResourceLoader.Load<Texture2D>(path);
        ChipTextureCache[path] = tex;
        return tex;
    }

    private void ApplyPanelHighlight(bool isActiveTurn, bool isSelectedForBet, bool isLocalPlayer)
    {
        bool emphasized = isLocalPlayer || isSelectedForBet;

        StyleBoxFlat style = new()
        {
            BgColor = isActiveTurn
                ? new Color(0.055f, 0.135f, 0.095f, 0.92f)
                : emphasized
                    ? new Color(0.035f, 0.085f, 0.068f, 0.86f)
                    : new Color(0.022f, 0.055f, 0.045f, 0.80f),
            BorderColor = isActiveTurn
                ? new Color(1.0f, 0.90f, 0.38f, 1.0f)
                : emphasized
                    ? new Color(0.92f, 0.76f, 0.28f, 0.92f)
                    : new Color(0.80f, 0.66f, 0.24f, 0.42f),
            CornerRadiusTopLeft = 16,
            CornerRadiusTopRight = 16,
            CornerRadiusBottomLeft = 16,
            CornerRadiusBottomRight = 16,
            BorderWidthLeft = isActiveTurn ? 3 : 2,
            BorderWidthTop = isActiveTurn ? 3 : 2,
            BorderWidthRight = isActiveTurn ? 3 : 2,
            BorderWidthBottom = isActiveTurn ? 3 : 2,
            ShadowColor = isActiveTurn
                ? new Color(1.0f, 0.84f, 0.22f, 0.58f)
                : emphasized
                    ? new Color(0.95f, 0.78f, 0.22f, 0.26f)
                    : new Color(0.0f, 0.0f, 0.0f, 0.50f),
            ShadowSize = isActiveTurn ? 14 : emphasized ? 9 : 6,
            ShadowOffset = new Vector2(0, 4)
        };

        _occupiedPanel.AddThemeStyleboxOverride("panel", style);

        _turnPulseTween?.Kill();
        if (isActiveTurn)
        {
            _turnPulseTween = CreateTween().SetLoops();
            _turnPulseTween.TweenProperty(_occupiedPanel, "modulate", new Color(1.07f, 1.04f, 0.94f), 0.7f)
                .SetTrans(Tween.TransitionType.Sine);
            _turnPulseTween.TweenProperty(_occupiedPanel, "modulate", Colors.White, 0.7f)
                .SetTrans(Tween.TransitionType.Sine);
        }
        else
        {
            _occupiedPanel.Modulate = Colors.White;
        }
    }

    private void RenderCards(TableSeatState state)
    {
        foreach (Node child in _cardsArea.GetChildren())
        {
            child.QueueFree();
        }

        if (!state.IsParticipatingInRound || state.Hands.Count == 0)
        {
            _lastRenderedCardCount = 0;
            return;
        }

        int totalCards = 0;
        foreach (Hand hand in state.Hands)
        {
            totalCards += hand.Cards.Count;
        }

        bool animateNewest = totalCards > _lastRenderedCardCount;
        int renderedIndex = 0;

        float areaWidth = Math.Max(190f, _cardsArea.Size.X);
        float cardWidth = state.Hands.Count > 1 ? 56f : 68f;
        float cardHeight = cardWidth * (224f / 160f);
        float handGap = state.Hands.Count > 1 ? 14f : 0f;

        float step = state.Hands.Count > 1 ? 16f : 24f;
        float totalWidth = 0f;
        for (int h = 0; h < state.Hands.Count; h++)
        {
            int cCount = state.Hands[h].Cards.Count;
            if (cCount > 0)
            {
                totalWidth += cardWidth + (cCount - 1) * step;
                if (h < state.Hands.Count - 1)
                {
                    totalWidth += handGap;
                }
            }
        }

        float startX = Math.Max(4f, (areaWidth - totalWidth) * 0.5f);
        float cursorX = startX;

        for (int h = 0; h < state.Hands.Count; h++)
        {
            Hand hand = state.Hands[h];
            bool isFocusedHand = state.Hands.Count > 1 && h == state.ActiveHandIndex;
            float yOffset = isFocusedHand ? 2f : 10f;

            for (int c = 0; c < hand.Cards.Count; c++)
            {
                CardView cardView = _cardScene.Instantiate<CardView>();
                cardView.CustomMinimumSize = new Vector2(cardWidth, cardHeight);
                cardView.Size = new Vector2(cardWidth, cardHeight);
                cardView.Position = new Vector2(cursorX, yOffset);
                _cardsArea.AddChild(cardView);

                bool isNewCard = animateNewest && renderedIndex >= _lastRenderedCardCount;
                float fanAngle = (c - (hand.Cards.Count - 1) * 0.5f) * 3.2f;
                cardView.SetCard(hand.Cards[c], faceDown: false, animateDeal: isNewCard, fanAngleDegrees: fanAngle);

                cursorX += step;
                renderedIndex++;
            }

            if (hand.Cards.Count > 0)
            {
                cursorX += (cardWidth - step) + handGap;
            }
        }

        _lastRenderedCardCount = totalCards;
    }

    private void StyleStatusBadge(Color borderColor, Color bgColor)
    {
        StyleBoxFlat pill = new()
        {
            ContentMarginLeft = 8f,
            ContentMarginTop = 4f,
            ContentMarginRight = 8f,
            ContentMarginBottom = 4f,
            BgColor = bgColor,
            BorderColor = borderColor,
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            CornerRadiusBottomLeft = 10,
            CornerRadiusBottomRight = 10
        };
        _statusBadge.AddThemeStyleboxOverride("panel", pill);
    }

    private void RenderStatus(
        TableSeatState state,
        TablePhase phase,
        bool isActiveTurn,
        bool isSelectedForBet,
        bool isLocalPlayer,
        bool canControlSeat)
    {
        if (phase != TablePhase.RoundOver)
        {
            _celebratedRound = false;
        }

        if (phase == TablePhase.Betting)
        {
            if (state.Player is not null && state.Player.Money <= 0)
            {
                _statusLabel.Text = "Sin fondos";
                _statusLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.72f, 0.72f));
                StyleStatusBadge(new Color(0.85f, 0.30f, 0.30f, 0.7f), new Color(0.16f, 0.03f, 0.04f, 0.88f));
            }
            else if (state.PendingBet > 0)
            {
                _statusLabel.Text = isSelectedForBet ? "Listo (tu apuesta)" : "Listo para repartir";
                _statusLabel.AddThemeColorOverride("font_color", new Color(0.76f, 1.0f, 0.78f));
                StyleStatusBadge(new Color(0.45f, 0.88f, 0.52f, 0.7f), new Color(0.03f, 0.12f, 0.06f, 0.90f));
            }
            else
            {
                _statusLabel.Text = !canControlSeat
                    ? "Esperando apuesta"
                    : isSelectedForBet
                        ? "Coloca fichas abajo"
                        : "Clic para apostar";
                _statusLabel.AddThemeColorOverride("font_color", new Color(0.98f, 0.94f, 0.80f));
                StyleStatusBadge(new Color(0.85f, 0.72f, 0.28f, 0.45f), new Color(0.015f, 0.045f, 0.035f, 0.88f));
            }
            return;
        }

        if (!state.IsParticipatingInRound || state.Hands.Count == 0)
        {
            _statusLabel.Text = "Esperando ronda";
            _statusLabel.AddThemeColorOverride("font_color", new Color(0.90f, 0.88f, 0.80f));
            StyleStatusBadge(new Color(0.70f, 0.65f, 0.45f, 0.35f), new Color(0.015f, 0.04f, 0.03f, 0.85f));
            return;
        }

        if (phase == TablePhase.RoundOver)
        {
            List<string> parts = [];
            HandOutcome primaryOutcome = HandOutcome.Lose;

            for (int h = 0; h < state.Hands.Count; h++)
            {
                int val = state.Hands[h].GetBlackJackValue();
                RoundSettlement? outcome = h < state.HandOutcomes.Count ? state.HandOutcomes[h] : null;
                if (outcome.HasValue)
                {
                    parts.Add($"{outcome.Value.Label} ({val})");
                    primaryOutcome = outcome.Value.Outcome;
                }
            }

            _statusLabel.Text = string.Join(" | ", parts);
            Color color = primaryOutcome switch
            {
                HandOutcome.NaturalBlackjack => new Color(1.0f, 0.95f, 0.45f),
                HandOutcome.Win => new Color(0.68f, 1.0f, 0.72f),
                HandOutcome.Push => new Color(0.80f, 0.93f, 1.0f),
                _ => new Color(1.0f, 0.70f, 0.70f)
            };
            _statusLabel.AddThemeColorOverride("font_color", color);

            if (primaryOutcome == HandOutcome.NaturalBlackjack)
            {
                StyleStatusBadge(new Color(1.0f, 0.88f, 0.32f, 0.95f), new Color(0.18f, 0.13f, 0.02f, 0.94f));
            }
            else if (primaryOutcome == HandOutcome.Win)
            {
                StyleStatusBadge(new Color(0.45f, 0.92f, 0.55f, 0.85f), new Color(0.03f, 0.15f, 0.07f, 0.92f));
            }
            else if (primaryOutcome == HandOutcome.Push)
            {
                StyleStatusBadge(new Color(0.55f, 0.78f, 0.95f, 0.75f), new Color(0.04f, 0.10f, 0.16f, 0.90f));
            }
            else
            {
                StyleStatusBadge(new Color(0.85f, 0.30f, 0.30f, 0.75f), new Color(0.18f, 0.04f, 0.05f, 0.90f));
            }

            if (!_celebratedRound && (primaryOutcome == HandOutcome.NaturalBlackjack || primaryOutcome == HandOutcome.Win))
            {
                _celebratedRound = true;
                int totalNetWin = 0;
                for (int h = 0; h < state.HandOutcomes.Count; h++)
                {
                    RoundSettlement? settlement = state.HandOutcomes[h];
                    if (settlement.HasValue && (settlement.Value.Outcome == HandOutcome.NaturalBlackjack || settlement.Value.Outcome == HandOutcome.Win))
                    {
                        int bet = h < state.HandBets.Count ? state.HandBets[h] : 0;
                        totalNetWin += Math.Max(0, settlement.Value.Payout - bet);
                    }
                }
                TriggerWinCelebration(primaryOutcome == HandOutcome.NaturalBlackjack, totalNetWin);
            }
            return;
        }

        // PlayerTurns phase
        List<string> scores = [];
        for (int h = 0; h < state.Hands.Count; h++)
        {
            int val = state.Hands[h].GetBlackJackValue();
            string marker = (isActiveTurn && h == state.ActiveHandIndex && state.Hands.Count > 1) ? "*" : "";
            scores.Add(val > 21 ? $"{marker}BUST ({val})" : $"{marker}{val}");
        }

        string prefix = isActiveTurn
            ? (isLocalPlayer ? "TU TURNO: " : "TURNO: ")
            : "Total: ";
        _statusLabel.Text = prefix + string.Join(" / ", scores);
        _statusLabel.AddThemeColorOverride("font_color", isActiveTurn
            ? new Color(1.0f, 0.95f, 0.55f)
            : new Color(0.96f, 0.95f, 0.90f));
        StyleStatusBadge(
            isActiveTurn ? new Color(1.0f, 0.88f, 0.32f, 0.95f) : new Color(0.80f, 0.68f, 0.26f, 0.40f),
            isActiveTurn ? new Color(0.14f, 0.11f, 0.02f, 0.92f) : new Color(0.015f, 0.045f, 0.035f, 0.88f));
    }

    private void TriggerWinCelebration(bool isBlackjack, int netWin)
    {
        if (_winParticles is not null)
        {
            _winParticles.Restart();
        }

        Label popup = new()
        {
            Text = isBlackjack
                ? (netWin > 0 ? $"BLACKJACK! +${netWin}" : "BLACKJACK!")
                : (netWin > 0 ? $"+${netWin}" : "GANASTE!"),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            Size = new Vector2(Size.X, 34),
            Position = new Vector2(0, 76)
        };
        popup.AddThemeFontSizeOverride("font_size", isBlackjack ? 20 : 22);
        popup.AddThemeColorOverride("font_color", isBlackjack
            ? new Color(1.0f, 0.92f, 0.35f)
            : new Color(0.55f, 1.0f, 0.62f));
        popup.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.08f, 0.05f, 0.95f));
        popup.AddThemeConstantOverride("outline_size", 5);
        AddChild(popup);

        Tween tween = CreateTween().SetParallel(true);
        tween.TweenProperty(popup, "position:y", popup.Position.Y - 46f, 1.05f)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);
        tween.TweenProperty(popup, "modulate:a", 0.0f, 0.45f).SetDelay(0.60f);
        tween.Chain().TweenCallback(Callable.From(popup.QueueFree));
    }

    private static int SumList(List<int> values)
    {
        int sum = 0;
        foreach (int v in values)
        {
            sum += v;
        }
        return sum;
    }
}
