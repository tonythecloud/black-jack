using Xunit;

public class DealerTests
{
    [Fact]
    public void StartRound_DealsTwoCardsFromProvidedDeck()
    {
        var deck = new Deck();
        var dealer = new Dealer(deck);
        Assert.Same(deck, dealer.Deck);
        Assert.Empty(dealer.Hand.Cards);
        Assert.Equal(52, deck.Cards.Count);

        dealer.StartRound();

        Assert.Equal(2, dealer.Hand.Cards.Count);
        Assert.Equal(50, deck.Cards.Count);
    }

    [Fact]
    public void Constructor_NullDeck_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Dealer(null!));
    }
}
