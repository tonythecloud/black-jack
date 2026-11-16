using System;

/// <summary>
/// Holds the dealer's deck and current hand.
/// </summary>
public class Dealer
{
    public Deck Deck { get; }
    public Hand Hand { get; private set; }
    private bool _roundInProgress;

    /// <summary>
    /// Creates a dealer with a deck and an empty hand.
    /// </summary>
    /// <param name="deck">Deck used by the dealer.</param>
    public Dealer(Deck deck)
    {
        Deck = deck ?? throw new ArgumentNullException(nameof(deck));
        Hand = new Hand();
    }

    /// <summary>
    /// Starts a round by dealing a new two-card hand.
    /// </summary>
    public void StartRound()
    {
        if (_roundInProgress)
        {
            throw new InvalidOperationException("The dealer already has an active round.");
        }

        Hand = new Hand(Deck);
        _roundInProgress = true;
    }

    /// <summary>
    /// Ends the current round and replaces the dealer's hand with an empty hand.
    /// </summary>
    public void EndRound()
    {
        Hand = new Hand();
        _roundInProgress = false;
    }
}
