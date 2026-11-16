using System;
using System.Collections.Generic;

// Represents a blackjack player with bankroll, betting, and hand management.
// This class was created by Anthony Figueroa.
/// <summary>
/// Holds a player's identity, integer bankroll, and hands.
/// </summary>
public class Player
{
    public const int MaximumHands = 4;

    private readonly List<Hand> _hands = [];

    public string Name { get; }
    public int Money { get; private set; }
    public IReadOnlyList<Hand> Hands => _hands;

    /// <summary>
    /// Creates a player without any hands.
    /// </summary>
    /// <param name="name">Player's name.</param>
    /// <param name="startingMoney">Player's starting bankroll.</param>
    public Player(string name, int startingMoney)
    {
        if (startingMoney < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(startingMoney), "Starting money cannot be negative.");
        }

        Name = name;
        Money = startingMoney;
    }

    /// <summary>
    /// Deducts and returns a valid bet.
    /// </summary>
    /// <param name="amount">Positive amount no greater than the player's bankroll.</param>
    /// <returns>The amount deducted from the player's bankroll.</returns>
    public int Bet(int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "A bet must be greater than zero.");
        }

        if (amount > Money)
        {
            throw new InvalidOperationException("A bet cannot exceed the player's available money.");
        }

        Money -= amount;
        return amount;
    }

    /// <summary>
    /// Adds a positive payout to the player's bankroll.
    /// </summary>
    /// <param name="amount">Amount to add to the bankroll.</param>
    public void CollectWinnings(int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Winnings must be greater than zero.");
        }

        Money = checked(Money + amount);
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
