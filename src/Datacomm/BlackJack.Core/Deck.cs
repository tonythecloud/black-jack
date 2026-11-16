/*
Author: Anthony Figueroa 
Class: Deck.cs
Purpose: Deck Class field for making decks with their properties

*/
using System;
using System.Collections.Generic;

public class Deck
{
    public List<Card> Cards { get; } = [];

    /// <summary>
    /// Creates an unshuffled standard deck of 52 cards.
    /// </summary>
    public Deck()
    {
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            foreach (Rank rank in Enum.GetValues<Rank>())
            {
                Cards.Add(new Card(suit, rank));
            }
        }
    }

    /// <summary>
    /// Shuffles the cards in the deck.
    /// </summary>
    public void Shuffle()
    {
        for (int i = 0; i < Cards.Count - 1; i++)
        {
            int j = Random.Shared.Next(i, Cards.Count);
            (Cards[i], Cards[j]) = (Cards[j], Cards[i]);
        }
    }

    /// <summary>
    /// Draws the top card of the deck and removes it from the deck.
    /// </summary>
    /// <returns>The top card of the deck.</returns>
    public Card DrawCard()
    {
        if (Cards.Count == 0)
        {
            throw new InvalidOperationException("Cannot draw a card from an empty deck.");
        }

        Card lastCard = Cards[^1];
        Cards.RemoveAt(Cards.Count - 1);
        return lastCard;
    }
}