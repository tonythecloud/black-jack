using System;

/// <summary>
/// Coordinates a player's bets, the pot, and the dealer's round lifecycle.
/// </summary>
public class BlackJackGame
{
    public Player Player { get; }
    public Dealer Dealer { get; }
    public int Pot { get; private set; }

    /// <summary>
    /// Creates a game with its player and dealer.
    /// </summary>
    public BlackJackGame(Player player, Dealer dealer)
    {
        Player = player ?? throw new ArgumentNullException(nameof(player));
        Dealer = dealer ?? throw new ArgumentNullException(nameof(dealer));
    }

    /// <summary>
    /// Places a player's bet into the pot and returns the amount added.
    /// </summary>
    /// <param name="amount">Positive amount no greater than the player's bankroll.</param>
    /// <returns>The amount added to the pot.</returns>
    public int PlaceBet(int amount)
    {
        if (amount > int.MaxValue - Pot)
        {
            throw new InvalidOperationException("The pot cannot exceed the maximum integer value.");
        }

        int bet = Player.Bet(amount);
        Pot += bet;
        return bet;
    }

    /// <summary>
    /// Deals the dealer's hand for a new round.
    /// </summary>
    public void StartRound()
    {
        Dealer.StartRound();
    }

    /// <summary>
    /// Discards the dealer's hand at the end of a round.
    /// </summary>
    public void EndRound()
    {
        Dealer.EndRound();
    }
}
