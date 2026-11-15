using System;
using System.Collections.Generic;

/// <summary>
/// Holds a player's identity, bankroll, and hands for round testing.
/// </summary>
public class Player
{
    public const int MaximumHands = 4;

    private readonly List<Hand> _hands = [];

    public string Name { get; }
    public decimal Money { get; }
    public IReadOnlyList<Hand> Hands => _hands;

    /// <summary>
    /// Creates a player without any hands.
    /// </summary>
    /// <param name="name">Player's name.</param>
    /// <param name="startingMoney">Player's starting bankroll.</param>
    public Player(string name, decimal startingMoney)
    {
        Name = name;
        Money = startingMoney;
    }

    /// <summary>
    /// Adds a new two-card hand dealt from the specified deck.
    /// </summary>
    /// <param name="deck">Deck to deal from.</param>
    public void StartNewHand(Deck deck)
    {
        if (_hands.Count >= MaximumHands)
        {
            throw new InvalidOperationException($"A player cannot have more than {MaximumHands} hands.");
        }

        _hands.Add(new Hand(deck));
    }

    /// <summary>
    /// Splits an exactly two-card hand by moving its last card into a new hand.
    /// No card is drawn from the deck.
    /// </summary>
    /// <param name="handIndex">Index of the hand to split.</param>
    /// <returns>The newly created one-card hand.</returns>
    public Hand Split(int handIndex)
    {
        if (handIndex < 0 || handIndex >= _hands.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(handIndex));
        }

        if (_hands.Count >= MaximumHands)
        {
            throw new InvalidOperationException($"A player cannot have more than {MaximumHands} hands.");
        }

        Hand handToSplit = _hands[handIndex];
        if (handToSplit.Cards.Count != 2)
        {
            throw new InvalidOperationException("Only a hand containing exactly two cards can be split.");
        }

        Card lastCard = handToSplit.Cards[^1];
        Hand newHand = new();
        newHand.Cards.Add(lastCard);
        handToSplit.Cards.RemoveAt(handToSplit.Cards.Count - 1);
        _hands.Add(newHand);
        return newHand;
    }
}
