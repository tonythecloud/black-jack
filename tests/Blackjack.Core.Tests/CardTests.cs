using Xunit;

public class CardTests
{
    [Theory]
    [InlineData(Rank.Two, 2)]
    [InlineData(Rank.Nine, 9)]
    [InlineData(Rank.Ten, 10)]
    [InlineData(Rank.Jack, 10)]
    [InlineData(Rank.Queen, 10)]
    [InlineData(Rank.King, 10)]
    [InlineData(Rank.Ace, 11)]
    public void GetBlackjackValue_ReturnsExpectedValue(Rank rank, int expected)
    {
        var card = new Card(Suit.Spades, rank);
        Assert.Equal(expected, card.GetBlackjackValue());
    }

    [Fact]
    public void Constructor_PreservesSuitAndRank()
    {
        var card = new Card(Suit.Hearts, Rank.Queen);
        Assert.Equal(Suit.Hearts, card.Suit);
        Assert.Equal(Rank.Queen, card.Rank);
        Assert.Equal("Queen of Hearts", card.ToString());
    }
}
