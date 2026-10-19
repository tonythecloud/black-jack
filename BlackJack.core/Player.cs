public class Player
{
    public string Name { get; }
    public decimal Money { get; private set; }
    public Hand? Hand { get; private set; }

    public Player(string name, decimal startingMoney)
    {
        Name = name;
        Money = startingMoney;
    }

    public void StartNewHand(Deck deck)
    {
        Hand = new Hand(deck);
    }

    public void DrawCard(Deck deck)
    {
        if (Hand is null)
        {
            throw new InvalidOperationException("Start a hand before drawing a card.");
        }

        Hand.DrawCard(deck);
    }
}