/*
Author: Anthony Figueroa 
Class: Hand.cs
Purpose: Hand class for player's hand infomation 
         through the round
*/
public class Hand
{
    public List<Card> Cards { get; } = []; 

/// <summary>
/// Create hand based on deck
/// </summary>
/// <param name="deck"></param>
    public Hand(Deck deck)
    {
        int n = 2; // draw 2 cards as per BlackJack rules
        for (int i = 0; i < n; i++)
        {
            Cards.Add(deck.DrawCard());
        }

    }

/// <summary>
/// Draws card from given deck
/// </summary>
/// <param name="deck">Deck from where to draw card</param>
    public void DrawCard(Deck deck)
    {
        Cards.Add(deck.DrawCard());
    }

/// <summary>
/// Get the value of current hand based off blackjack
/// NOTE: Aces count as 1 or 11 depending on hand value
/// </summary>
/// <returns>Value of hand in blackjack</returns>
    public int GetBlackJackValue()
    {
        int aces = 0; 
        int value = 0; 
        foreach (Card card in Cards)
        {
            if (card.GetBlackJackValue() == 11)
            {
                aces ++; 
            }
        value += card.GetBlackJackValue();
        }
        while (value > 21 && aces > 0)
        {
            value -= 10; 
            aces --; 
        }
        return value; 
    }
}