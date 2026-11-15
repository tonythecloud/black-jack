using System;

/// <summary>
/// Holds the dealer's deck and current hand.
/// </summary>
public class Dealer
{
    public Deck Deck { get; }
    public Hand Hand { get; }

    /// <summary>
    /// Creates a dealer with a deck and an initial two-card hand.
    /// </summary>
    /// <param name="deck">Deck used by the dealer.</param>
    public Dealer(Deck deck)
    {
        Deck = deck ?? throw new ArgumentNullException(nameof(deck));
        Hand = new Hand(Deck);
    }
}
