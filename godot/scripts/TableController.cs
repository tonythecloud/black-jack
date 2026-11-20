using System;
using System.Collections.Generic;
using System.Linq;

namespace BlackjackGodot;

public enum TablePhase
{
    Betting,
    PlayerTurns,
    RoundOver
}

/// <summary>
/// Multi-seat Blackjack table coordinator built on top of BlackJack.Core.
/// All actions (Sit, Bet, Deal, Hit, Stand, Split) flow through this class so a
/// Datacomm networking layer can invoke the exact same methods as local UI controls.
/// </summary>
public sealed class TableController
{
    public const int SeatCount = 5;
    public const int DefaultStartingMoney = 1000;

    private readonly TableSeatState[] _seats;

    public IReadOnlyList<TableSeatState> Seats => _seats;
    public Deck Deck { get; private set; }
    public Dealer Dealer { get; private set; }
    public TablePhase Phase { get; private set; } = TablePhase.Betting;
    public int ActiveSeatIndex { get; private set; } = -1;
    public bool DealerHoleCardHidden { get; private set; } = true;
    public string StatusMessage { get; private set; } = "Selecciona un asiento, coloca tu apuesta y presiona Repartir.";

    public event Action? StateChanged;

    public TableController()
    {
        _seats = new TableSeatState[SeatCount];
        for (int i = 0; i < SeatCount; i++)
        {
            _seats[i] = new TableSeatState(i);
        }

        Deck = new Deck();
        Deck.Shuffle();
        Dealer = new Dealer(Deck);
    }

    public bool SitPlayer(int seatIndex, string name, int startingMoney = DefaultStartingMoney, bool isRemote = false, string? connectionId = null)
    {
        if (Phase != TablePhase.Betting || !IsValidSeat(seatIndex))
        {
            return false;
        }

        TableSeatState seat = _seats[seatIndex];
        if (seat.IsOccupied)
        {
            return false;
        }

        string cleanName = string.IsNullOrWhiteSpace(name) ? $"Jugador {seatIndex + 1}" : name.Trim();
        int validMoney = Math.Max(10, startingMoney);

        seat.Player = new Player(cleanName, validMoney);
        seat.IsRemote = isRemote;
        seat.ConnectionId = connectionId;
        seat.PendingBet = 0;
        seat.ClearRoundState();

        StatusMessage = $"{cleanName} se sentó en el Asiento {seatIndex + 1}.";
        NotifyChanged();
        return true;
    }

    public bool LeaveSeat(int seatIndex)
    {
        if (Phase == TablePhase.PlayerTurns || !IsValidSeat(seatIndex))
        {
            return false;
        }

        TableSeatState seat = _seats[seatIndex];
        if (!seat.IsOccupied)
        {
            return false;
        }

        string? leavingName = seat.Player?.Name;
        seat.Player = null;
        seat.IsRemote = false;
        seat.ConnectionId = null;
        seat.PendingBet = 0;
        seat.ClearRoundState();

        StatusMessage = $"{leavingName} dejó el Asiento {seatIndex + 1}.";
        NotifyChanged();
        return true;
    }

    public bool AddBetChip(int seatIndex, int chipValue)
    {
        if (Phase != TablePhase.Betting || !IsValidSeat(seatIndex) || chipValue <= 0)
        {
            return false;
        }

        TableSeatState seat = _seats[seatIndex];
        if (!seat.IsOccupied || seat.Player is null)
        {
            return false;
        }

        int newBet = seat.PendingBet + chipValue;
        if (newBet > seat.Player.Money)
        {
            StatusMessage = $"{seat.Player.Name} no tiene fondos suficientes (máximo ${seat.Player.Money}).";
            NotifyChanged();
            return false;
        }

        seat.PendingBet = newBet;
        StatusMessage = $"{seat.Player.Name} apuesta ${seat.PendingBet}.";
        NotifyChanged();
        return true;
    }

    public bool ClearBet(int seatIndex)
    {
        if (Phase != TablePhase.Betting || !IsValidSeat(seatIndex))
        {
            return false;
        }

        TableSeatState seat = _seats[seatIndex];
        if (!seat.IsOccupied)
        {
            return false;
        }

        seat.PendingBet = 0;
        StatusMessage = $"Apuesta reiniciada en Asiento {seatIndex + 1}.";
        NotifyChanged();
        return true;
    }

    public bool CanStartRound()
    {
        return Phase == TablePhase.Betting &&
               _seats.Any(s => s.IsOccupied && s.Player is not null && s.PendingBet > 0 && s.PendingBet <= s.Player.Money);
    }

    public bool StartRound()
    {
        if (!CanStartRound())
        {
            return false;
        }

        // Fresh shuffled 52-card deck per round, matching Program.cs behavior
        Deck = new Deck();
        Deck.Shuffle();
        Dealer = new Dealer(Deck);
        Dealer.StartRound();
        DealerHoleCardHidden = true;

        foreach (TableSeatState seat in _seats)
        {
            seat.ClearRoundState();
            if (!seat.IsOccupied || seat.Player is null || seat.PendingBet <= 0)
            {
                continue;
            }

            // Deduct bet through BlackJackGame to preserve core contract
            BlackJackGame seatGame = new(seat.Player, Dealer);
            int placedBet = seatGame.PlaceBet(seat.PendingBet);

            Hand initialHand = new(Deck);
            seat.Hands.Add(initialHand);
            seat.HandBets.Add(placedBet);
            seat.HandOutcomes.Add(null);
            seat.ActiveHandIndex = 0;
            seat.IsParticipatingInRound = true;
        }

        Phase = TablePhase.PlayerTurns;
        ActiveSeatIndex = -1;

        if (!AdvanceToNextPlayableTurn())
        {
            RunDealerAndSettle();
        }
        else
        {
            UpdateTurnStatus();
        }

        NotifyChanged();
        return true;
    }

    public bool Hit()
    {
        if (Phase != TablePhase.PlayerTurns || !IsValidSeat(ActiveSeatIndex))
        {
            return false;
        }

        TableSeatState seat = _seats[ActiveSeatIndex];
        Hand? hand = seat.ActiveHand;
        if (hand is null)
        {
            return false;
        }

        hand.DrawCard(Deck);

        if (hand.GetBlackJackValue() >= 21)
        {
            if (!AdvanceToNextPlayableTurn())
            {
                RunDealerAndSettle();
            }
            else
            {
                UpdateTurnStatus();
            }
        }
        else
        {
            UpdateTurnStatus();
        }

        NotifyChanged();
        return true;
    }

    public bool Stand()
    {
        if (Phase != TablePhase.PlayerTurns || !IsValidSeat(ActiveSeatIndex))
        {
            return false;
        }

        if (!AdvanceToNextPlayableTurn())
        {
            RunDealerAndSettle();
        }
        else
        {
            UpdateTurnStatus();
        }

        NotifyChanged();
        return true;
    }

    public bool CanSplitActiveHand()
    {
        if (Phase != TablePhase.PlayerTurns || !IsValidSeat(ActiveSeatIndex))
        {
            return false;
        }

        TableSeatState seat = _seats[ActiveSeatIndex];
        Hand? hand = seat.ActiveHand;
        if (seat.Player is null || hand is null)
        {
            return false;
        }

        if (seat.Hands.Count >= Player.MaximumHands || hand.Cards.Count != 2)
        {
            return false;
        }

        if (seat.Player.Money < seat.ActiveHandBet)
        {
            return false;
        }

        return hand.Cards[0].GetBlackjackValue() == hand.Cards[1].GetBlackjackValue();
    }

    public bool Split()
    {
        if (!CanSplitActiveHand())
        {
            return false;
        }

        TableSeatState seat = _seats[ActiveSeatIndex];
        Hand currentHand = seat.ActiveHand!;
        int extraBet = seat.Player!.Bet(seat.ActiveHandBet);

        Card secondCard = currentHand.Cards[^1];
        currentHand.Cards.RemoveAt(currentHand.Cards.Count - 1);

        Hand splitHand = new();
        splitHand.Cards.Add(secondCard);

        // Deal one replacement card to each split hand
        currentHand.DrawCard(Deck);
        splitHand.DrawCard(Deck);

        int insertAt = seat.ActiveHandIndex + 1;
        seat.Hands.Insert(insertAt, splitHand);
        seat.HandBets.Insert(insertAt, extraBet);
        seat.HandOutcomes.Insert(insertAt, null);

        if (currentHand.GetBlackJackValue() >= 21)
        {
            if (!AdvanceToNextPlayableTurn())
            {
                RunDealerAndSettle();
            }
            else
            {
                UpdateTurnStatus();
            }
        }
        else
        {
            StatusMessage = $"{seat.Player.Name} dividió su mano. Turno de Mano {seat.ActiveHandIndex + 1}.";
        }

        NotifyChanged();
        return true;
    }

    public void ResetForNextRound()
    {
        if (Phase != TablePhase.RoundOver)
        {
            return;
        }

        Dealer.EndRound();
        DealerHoleCardHidden = true;
        ActiveSeatIndex = -1;

        foreach (TableSeatState seat in _seats)
        {
            seat.ClearRoundState();
            if (seat.IsOccupied && seat.Player is not null)
            {
                if (seat.Player.Money <= 0)
                {
                    seat.PendingBet = 0;
                }
                else if (seat.PendingBet > seat.Player.Money)
                {
                    seat.PendingBet = seat.Player.Money;
                }
            }
        }

        Phase = TablePhase.Betting;
        StatusMessage = "Nueva ronda: ajusta tus apuestas en los asientos y presiona Repartir.";
        NotifyChanged();
    }

    private bool AdvanceToNextPlayableTurn()
    {
        int startSeat = ActiveSeatIndex < 0 ? 0 : ActiveSeatIndex;

        for (int s = startSeat; s < SeatCount; s++)
        {
            TableSeatState seat = _seats[s];
            if (!seat.IsParticipatingInRound || seat.Hands.Count == 0)
            {
                continue;
            }

            int startHand = (s == ActiveSeatIndex) ? seat.ActiveHandIndex + 1 : 0;
            for (int h = startHand; h < seat.Hands.Count; h++)
            {
                if (seat.Hands[h].GetBlackJackValue() < 21)
                {
                    ActiveSeatIndex = s;
                    seat.ActiveHandIndex = h;
                    return true;
                }
            }
        }

        ActiveSeatIndex = -1;
        return false;
    }

    private void RunDealerAndSettle()
    {
        DealerHoleCardHidden = false;

        bool anyPlayerStanding = _seats
            .Where(s => s.IsParticipatingInRound)
            .SelectMany(s => s.Hands)
            .Any(h => h.GetBlackJackValue() <= 21);

        if (anyPlayerStanding)
        {
            while (Dealer.Hand.GetBlackJackValue() < 17)
            {
                Dealer.Hand.DrawCard(Deck);
            }
        }

        foreach (TableSeatState seat in _seats)
        {
            if (!seat.IsParticipatingInRound || seat.Player is null)
            {
                continue;
            }

            bool allowNatural = seat.Hands.Count == 1;
            for (int h = 0; h < seat.Hands.Count; h++)
            {
                RoundSettlement settlement = RoundRules.EvaluateHand(
                    seat.Hands[h],
                    Dealer.Hand,
                    seat.HandBets[h],
                    allowNatural);

                seat.HandOutcomes[h] = settlement;
                if (settlement.Payout > 0)
                {
                    seat.Player.CollectWinnings(settlement.Payout);
                }
            }
        }

        Phase = TablePhase.RoundOver;
        int dealerTotal = Dealer.Hand.GetBlackJackValue();
        StatusMessage = dealerTotal > 21
            ? $"El Dealer se pasó ({dealerTotal}). ¡Ronda finalizada!"
            : $"El Dealer terminó con {dealerTotal}. ¡Ronda finalizada!";
    }

    private void UpdateTurnStatus()
    {
        if (!IsValidSeat(ActiveSeatIndex))
        {
            return;
        }

        TableSeatState seat = _seats[ActiveSeatIndex];
        string handInfo = seat.Hands.Count > 1 ? $" (Mano {seat.ActiveHandIndex + 1}/{seat.Hands.Count})" : "";
        StatusMessage = $"Turno de {seat.Player?.Name} — Asiento {seat.SeatIndex + 1}{handInfo}.";
    }

    private static bool IsValidSeat(int seatIndex) => seatIndex >= 0 && seatIndex < SeatCount;

    private void NotifyChanged() => StateChanged?.Invoke();
}
