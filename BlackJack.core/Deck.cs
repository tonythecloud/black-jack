/*
Author: Anthony Figueroa 
Class: Cards.cs
Purpose: Deck Class field for making decks with their properties

*/
public class Deck
{
    public List<Card> Cards { get; } = [];

    /// <summary>
    /// Creates UNSHUFFLED deck of 52 cards 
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
    /// Shuffles deck at random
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
    /// Draws top card of the deck and removes it from deck
    /// </summary>
    /// <returns>Top card of deck</returns>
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