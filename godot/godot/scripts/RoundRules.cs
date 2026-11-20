namespace BlackjackGodot;

public enum HandOutcome
{
    NaturalBlackjack,
    Win,
    Push,
    Bust,
    Lose
}

public readonly record struct RoundSettlement(HandOutcome Outcome, int Payout, string Label);

/// <summary>
/// Pure C# settlement rules extracted from Program.cs so both the Godot 2D table
/// and future Datacomm server/client code share the exact same payout rules.
/// </summary>
public static class RoundRules
{
    public static bool IsNaturalBlackjack(Hand hand)
    {
        return hand.Cards.Count == 2 && hand.GetBlackJackValue() == 21;
    }

    public static RoundSettlement EvaluateHand(Hand playerHand, Hand dealerHand, int bet, bool allowNatural = true)
    {
        int playerTotal = playerHand.GetBlackJackValue();
        int dealerTotal = dealerHand.GetBlackJackValue();
        bool playerNatural = allowNatural && IsNaturalBlackjack(playerHand);
        bool dealerNatural = IsNaturalBlackjack(dealerHand);

        if (playerNatural && dealerNatural)
        {
            return new RoundSettlement(HandOutcome.Push, bet, "EMPATE (BJ)");
        }

        if (playerNatural)
        {
            int payout = checked(bet * 2);
            return new RoundSettlement(HandOutcome.NaturalBlackjack, payout, $"BLACKJACK! +${bet}");
        }

        if (dealerNatural)
        {
            return new RoundSettlement(HandOutcome.Lose, 0, "DEALER BJ");
        }

        if (playerTotal > 21)
        {
            return new RoundSettlement(HandOutcome.Bust, 0, "BUST");
        }

        if (dealerTotal > 21 || playerTotal > dealerTotal)
        {
            int payout = checked(bet * 2);
            return new RoundSettlement(HandOutcome.Win, payout, $"GANASTE +${bet}");
        }

        if (playerTotal == dealerTotal)
        {
            return new RoundSettlement(HandOutcome.Push, bet, "EMPATE");
        }

        return new RoundSettlement(HandOutcome.Lose, 0, "PIERDES");
    }
}
