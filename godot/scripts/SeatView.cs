using System;
using System.Collections.Generic;
using Godot;

namespace BlackjackGodot;

/// <summary>
/// Visual 2D seat widget representing one of the 5 player seats around the casino table.
/// Supports empty ("+ Sentarse") and gold occupied states, individual player view tagging ("[TÚ]"),
/// active-turn highlight, bet display, live hand totals, split hands, and round outcome badges.
/// </summary>
public partial class SeatView : Control
{
    [Signal]
    public delegate void JoinRequestedEventHandler(int seatIndex);

    [Signal]
    public delegate void LeaveRequestedEventHandler(int seatIndex);

    [Signal]
    public delegate void SeatSelectedEventHandler(int seatIndex);

    private PackedScene _cardScene = null!;

    private Button _emptyButton = null!;
    private PanelContainer _occupiedPanel = null!;
    private Label _nameLabel = null!;
    private Label _moneyLabel = null!;
    private Button _leaveButton = null!;
    private Label _betLabel = null!;
    private Control _cardsArea = null!;
    private Label _statusLabel = null!;

    private int _seatIndex;
    private int _lastRenderedCardCount;

    public override void _Ready()
    {
        _cardScene = ResourceLoader.Load<PackedScene>("res://scenes/CardView.tscn");

        _emptyButton = GetNode<Button>("EmptySeatButton");
        _occupiedPanel = GetNode<PanelContainer>("OccupiedPanel");
        _nameLabel = GetNode<Label>("OccupiedPanel/Margin/VBox/HeaderRow/NameLabel");
        _moneyLabel = GetNode<Label>("OccupiedPanel/Margin/VBox/HeaderRow/MoneyLabel");
        _leaveButton = GetNode<Button>("OccupiedPanel/Margin/VBox/HeaderRow/LeaveButton");
        _betLabel = GetNode<Label>("OccupiedPanel/Margin/VBox/BetRow/BetLabel");
        _cardsArea = GetNode<Control>("OccupiedPanel/Margin/VBox/CardsArea");
        _statusLabel = GetNode<Label>("OccupiedPanel/Margin/VBox/StatusLabel");

        _emptyButton.Pressed += () => EmitSignal(SignalName.JoinRequested, _seatIndex);
        _leaveButton.Pressed += () => EmitSignal(SignalName.LeaveRequested, _seatIndex);
        _occupiedPanel.GuiInput += OnPanelGuiInput;
    }

    public void Configure(int seatIndex)
    {
        _seatIndex = seatIndex;
        if (_emptyButton is not null)
        {
            _emptyButton.Text = $"+ Sentarse\nAsiento {seatIndex + 1}";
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
            _emptyButton.Text = $"+ Sentarse\nAsiento {state.SeatIndex + 1}";
            _emptyButton.Disabled = phase != TablePhase.Betting;
            _lastRenderedCardCount = 0;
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

    private void ApplyPanelHighlight(bool isActiveTurn, bool isSelectedForBet, bool isLocalPlayer)
    {
        bool emphasized = isLocalPlayer || isSelectedForBet;

        StyleBoxFlat style = new()
        {
            BgColor = isActiveTurn
                ? new Color(0.84f, 0.65f, 0.14f, 0.96f)
                : emphasized
                    ? new Color(0.75f, 0.56f, 0.10f, 0.95f)
                    : new Color(0.62f, 0.45f, 0.08f, 0.92f),
            BorderColor = isActiveTurn
                ? new Color(1.0f, 0.96f, 0.58f, 1.0f)
                : emphasized
                    ? new Color(1.0f, 0.91f, 0.40f, 1.0f)
                    : new Color(0.95f, 0.79f, 0.22f, 0.92f),
            CornerRadiusTopLeft = 12,
            CornerRadiusTopRight = 12,
            CornerRadiusBottomLeft = 12,
            CornerRadiusBottomRight = 12,
            BorderWidthLeft = isActiveTurn ? 4 : emphasized ? 3 : 2,
            BorderWidthTop = isActiveTurn ? 4 : emphasized ? 3 : 2,
            BorderWidthRight = isActiveTurn ? 4 : emphasized ? 3 : 2,
            BorderWidthBottom = isActiveTurn ? 4 : emphasized ? 3 : 2,
            ShadowColor = isActiveTurn
                ? new Color(1.0f, 0.84f, 0.15f, 0.50f)
                : emphasized
                    ? new Color(1.0f, 0.82f, 0.15f, 0.30f)
                    : new Color(0.0f, 0.0f, 0.0f, 0.25f),
            ShadowSize = isActiveTurn ? 8 : emphasized ? 4 : 2
        };

        _occupiedPanel.AddThemeStyleboxOverride("panel", style);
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

        // Compute total horizontal span so cards stay centered inside the seat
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
                cardView.SetCard(hand.Cards[c], faceDown: false, animateDeal: isNewCard);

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

    private void RenderStatus(
        TableSeatState state,
        TablePhase phase,
        bool isActiveTurn,
        bool isSelectedForBet,
        bool isLocalPlayer,
        bool canControlSeat)
    {
        if (phase == TablePhase.Betting)
        {
            if (state.Player is not null && state.Player.Money <= 0)
            {
                _statusLabel.Text = "Sin fondos";
                _statusLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.72f, 0.72f));
            }
            else if (state.PendingBet > 0)
            {
                _statusLabel.Text = isSelectedForBet ? "Listo (tu apuesta)" : "Listo para repartir";
                _statusLabel.AddThemeColorOverride("font_color", new Color(0.78f, 1.0f, 0.80f));
            }
            else
            {
                _statusLabel.Text = !canControlSeat
                    ? "Esperando apuesta"
                    : isSelectedForBet
                        ? "Coloca fichas abajo"
                        : "Clic para apostar";
                _statusLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.97f, 0.88f));
            }
            return;
        }

        if (!state.IsParticipatingInRound || state.Hands.Count == 0)
        {
            _statusLabel.Text = "Esperando ronda";
            _statusLabel.AddThemeColorOverride("font_color", new Color(0.95f, 0.93f, 0.85f));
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
                HandOutcome.NaturalBlackjack => new Color(1.0f, 0.96f, 0.55f),
                HandOutcome.Win => new Color(0.70f, 1.0f, 0.72f),
                HandOutcome.Push => new Color(0.80f, 0.93f, 1.0f),
                _ => new Color(1.0f, 0.72f, 0.72f)
            };
            _statusLabel.AddThemeColorOverride("font_color", color);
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
            ? new Color(1.0f, 0.98f, 0.70f)
            : new Color(1.0f, 0.98f, 0.92f));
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
