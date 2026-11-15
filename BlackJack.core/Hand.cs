/*
Author: Anthony Figueroa 
Class: Hand.cs
Purpose: Hand class for player's hand infomation 
         through the round
*/
using System;
using System.Collections.Generic;

public class Hand
{
    public List<Card> Cards { get; } = [];

    /// <summary>
    /// Creates an empty hand.
    /// </summary>
    public Hand()
    {
    }

    /// <summary>
    /// Creates a hand by drawing its initial two cards from the deck.
    /// </summary>
    /// <param name="deck">Deck to draw the hand's cards from.</param>
    public Hand(Deck deck)
    {
        if (deck is null)
        {
            throw new ArgumentNullException(nameof(deck));
        }

        if (deck.Cards.Count < 2)
        {
            throw new InvalidOperationException("A new hand requires at least two cards in the deck.");
        }

        Cards.Add(deck.DrawCard());
        Cards.Add(deck.DrawCard());
    }

    /// <summary>
    /// Draws a card from the specified deck.
    /// </summary>
    /// <param name="deck">Deck to draw the card from.</param>
    public void DrawCard(Deck deck)
    {
        if (deck is null)
        {
            throw new ArgumentNullException(nameof(deck));
        }

        Cards.Add(deck.DrawCard());
    }

    /// <summary>
    /// Gets the blackjack value of the hand, counting aces as 1 when needed.
    /// </summary>
    /// <returns>The hand's blackjack value.</returns>
    public int GetBlackJackValue()
    {
        int aces = 0;
        int value = 0;
        foreach (Card card in Cards)
        {
            if (card.GetBlackjackValue() == 11)
            {
                aces++;
            }

            value += card.GetBlackjackValue();
        }

        while (value > 21 && aces > 0)
        {
            value -= 10;
            aces--;
        }

        return value;
    }
}