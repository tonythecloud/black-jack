/*
Author: Anthony Figueroa 
Class: Cards.cs
Purpose: Class file for Card creation in Black Jack game
*/

public enum Suit
{
    Clubs,
    Diamonds,
    Hearts,
    Spades
}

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

public class Card
{
    public Suit Suit { get; }
    public Rank Rank { get; }

    /// <summary>
    /// Creates a card with the specified suit and rank.
    /// </summary>

    public Card(Suit suit, Rank rank)
    {
        Suit = suit;
        Rank = rank;
    }

    /// <summary>
    /// Returns blackjack value of card
    /// </summary>
    /// <returns>The card's value, with an ace counted as 11.</returns>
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