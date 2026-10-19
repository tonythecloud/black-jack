public class Player
{
    public string Name { get; }
    public decimal Money { get; private set; }
    public List<Hand> Hands{ get; private set; }

    private 

    public Player(string name, decimal startingMoney)
    {
        Name = name;
        Money = startingMoney;
    }

    public void StartNewHand(Deck deck)
    {
        if (Hands.Count > 4)
        {
            throw new InvalidOperationException("Too many hands"); 
        }
        Hands.Add(new Hand(deck)); 
    }

    public void Hit(Deck deck)
    {
        if (Hand is null)
        {
            throw new InvalidOperationException("Start a hand before drawing a card.");
        }

        Hand.DrawCard(deck);
    }

    public int Bet(int bet)
    {
        if (bet > Money)
        {
            throw new InvalidOperationException("Not enough money to make bet"); 
        } 
        Money =- bet; 
        return bet; 
    }
    
    public void DoubleDown(Deck deck, int bet)
    {
        Hit(deck); 
        Bet(bet); 
    }

    public int Split()
    {
        //TODO 
    }
}