using Xunit;

public class HandTests
{
    private static Hand WithCards(params Rank[] ranks)
    {
        var hand = new Hand();
        foreach (var rank in ranks) hand.Cards.Add(new Card(Suit.Clubs, rank));
        return hand;
    }

    [Theory]
    [InlineData(20, Rank.King, Rank.Queen)]
    [InlineData(21, Rank.Ace, Rank.King)]
    [InlineData(12, Rank.Ace, Rank.Ace)]
    [InlineData(21, Rank.Ace, Rank.Ace, Rank.Nine)]
    [InlineData(13, Rank.Ace, Rank.Ace, Rank.King, Rank.Ace)]
    [InlineData(22, Rank.King, Rank.Queen, Rank.Two)]
    public void GetBlackJackValue_HandlesAcesAndTotals(int expected, params Rank[] ranks)
    {
        Assert.Equal(expected, WithCards(ranks).GetBlackJackValue());
    }

    [Fact]
    public void EmptyHand_HasZeroValue()
    {
        Assert.Equal(0, new Hand().GetBlackJackValue());
    }

    [Fact]
    public void NewHand_DealsTwoCards()
    {
        var deck = new Deck();
        var hand = new Hand(deck);
        Assert.Equal(2, hand.Cards.Count);
        Assert.Equal(50, deck.Cards.Count);
    }

    [Fact]
    public void NewHand_InsufficientCards_ThrowsWithoutDrawing()
    {
        var deck = new Deck();
        for (int i = 0; i < 51; i++) deck.DrawCard();
        Assert.Throws<InvalidOperationException>(() => new Hand(deck));
        Assert.Single(deck.Cards);
    }

    [Fact]
    public void DrawCard_AddsOneCard()
    {
        var deck = new Deck();
        var hand = new Hand();
        hand.DrawCard(deck);
        Assert.Single(hand.Cards);
        Assert.Equal(51, deck.Cards.Count);
    }

    [Fact]
    public void DrawCard_NullDeck_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Hand().DrawCard(null!));
    }
}
