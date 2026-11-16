/*
Author: Anthony Figueroa 
Class: Cards.cs
Purpose: Class file for Card creation in Black Jack game
*/

/// <summary>
/// Suits available in a standard deck.
/// </summary>
public enum Suit
{
    Clubs,
    Diamonds,
    Hearts,
    Spades
}

/// <summary>
/// Ranks available in a standard deck, with their numeric card values.
/// </summary>
public enum Rank
{
    Two = 2,
    Three = 3,
    Four = 4,
    Five = 5,
    Six = 6,
    Seven = 7,
    Eight = 8,
    Nine = 9,
    Ten = 10,
    Jack = 11,
    Queen = 12,
    King = 13,
    Ace = 14
}

/// <summary>
/// Represents a playing card.
/// </summary>
public class Card
{
    public Suit Suit { get; }
    public Rank Rank { get; }

    /// <summary>Creates a card with the specified suit and rank.</summary>
    public Card(Suit suit, Rank rank)
    {
        Suit = suit;
        Rank = rank;
    }

    /// <summary>
    /// Gets the blackjack value of the card. An ace is initially counted as 11.
    /// </summary>
    /// <returns>The card's blackjack value.</returns>
    public int GetBlackjackValue()
    {
        if (Rank == Rank.Jack ||
            Rank == Rank.Queen ||
            Rank == Rank.King)
        {
            return 10;
        }

        if (Rank == Rank.Ace)
        {
            return 11;
        }

        return (int)Rank;
    }

    public override string ToString()
    {
        return $"{Rank} of {Suit}";
    }
}