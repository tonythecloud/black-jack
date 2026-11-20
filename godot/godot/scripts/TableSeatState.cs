using System.Collections.Generic;

namespace BlackjackGodot;

/// <summary>
/// Represents one physical seat at the 2D Blackjack table.
/// Designed so each seat can be driven locally or bound to a remote Datacomm network client.
/// </summary>
public sealed class TableSeatState
{
    public int SeatIndex { get; }
    public Player? Player { get; set; }
    public bool IsRemote { get; set; }
    public string? ConnectionId { get; set; }

    public int PendingBet { get; set; }
    public List<Hand> Hands { get; } = [];
    public List<int> HandBets { get; } = [];
    public List<RoundSettlement?> HandOutcomes { get; } = [];
    public int ActiveHandIndex { get; set; }
    public bool IsParticipatingInRound { get; set; }

    public bool IsOccupied => Player is not null;

    public Hand? ActiveHand =>
        IsParticipatingInRound && ActiveHandIndex >= 0 && ActiveHandIndex < Hands.Count
            ? Hands[ActiveHandIndex]
            : null;

    public int ActiveHandBet =>
        IsParticipatingInRound && ActiveHandIndex >= 0 && ActiveHandIndex < HandBets.Count
            ? HandBets[ActiveHandIndex]
            : 0;

    public TableSeatState(int seatIndex)
    {
        SeatIndex = seatIndex;
    }

    public void ClearRoundState()
    {
        Hands.Clear();
        HandBets.Clear();
        HandOutcomes.Clear();
        ActiveHandIndex = 0;
        IsParticipatingInRound = false;
    }
}
