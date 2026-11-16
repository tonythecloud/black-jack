using Xunit;

public class DeckTests
{
    [Fact]
    public void NewDeck_Has52UniqueCards()
    {
        var deck = new Deck();
        Assert.Equal(52, deck.Cards.Count);
        Assert.Equal(52, deck.Cards.Select(c => (c.Suit, c.Rank)).Distinct().Count());
    }

    [Fact]
    public void DrawCard_RemovesOneCard()
    {
        var deck = new Deck();
        var expected = deck.Cards[^1];
        var drawn = deck.DrawCard();
        Assert.Same(expected, drawn);
        Assert.Equal(51, deck.Cards.Count);
    }

    [Fact]
    public void DrawCard_EmptyDeck_Throws()
    {
        var deck = new Deck();
        for (int i = 0; i < 52; i++) deck.DrawCard();
        Assert.Throws<InvalidOperationException>(() => deck.DrawCard());
    }

    [Fact]
    public void Shuffle_PreservesAllCards()
    {
        var deck = new Deck();
        var before = deck.Cards.Select(c => (c.Suit, c.Rank)).OrderBy(c => c.Suit).ThenBy(c => c.Rank).ToArray();
        deck.Shuffle();
        var after = deck.Cards.Select(c => (c.Suit, c.Rank)).OrderBy(c => c.Suit).ThenBy(c => c.Rank).ToArray();
        Assert.Equal(before, after);
    }
}
