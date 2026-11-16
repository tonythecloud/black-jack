using Xunit;

public class PlayerTests
{
    [Fact]
    public void Constructor_StoresIdentityAndBankroll()
    {
        var player = new Player("Alex", 250);
        Assert.Equal("Alex", player.Name);
        Assert.Equal(250, player.Money);
        Assert.Empty(player.Hands);
    }

    [Fact]
    public void StartNewHand_DealsTwoCards()
    {
        var player = new Player("Alex", 100);
        var deck = new Deck();
        player.StartNewHand(deck);
        Assert.Single(player.Hands);
        Assert.Equal(2, player.Hands[0].Cards.Count);
        Assert.Equal(50, deck.Cards.Count);
    }

    [Fact]
    public void StartNewHand_ExceedingMaximum_Throws()
    {
        var player = new Player("Alex", 100);
        var deck = new Deck();
        for (int i = 0; i < Player.MaximumHands; i++) player.StartNewHand(deck);
        Assert.Throws<InvalidOperationException>(() => player.StartNewHand(deck));
        Assert.Equal(Player.MaximumHands, player.Hands.Count);
    }

    [Fact]
    public void CollectWinnings_AddsAmountToBankroll()
    {
        var player = new Player("Alex", 100);

        player.CollectWinnings(50);

        Assert.Equal(150, player.Money);
    }

    [Fact]
    public void CollectWinnings_NonPositiveAmount_Throws()
    {
        var player = new Player("Alex", 100);

        Assert.Throws<ArgumentOutOfRangeException>(() => player.CollectWinnings(0));
        Assert.Equal(100, player.Money);
    }

    [Fact]
    public void Split_MovesSecondCardToNewHand_WithoutDrawing()
    {
        var player = new Player("Alex", 100);
        var deck = new Deck();
        player.StartNewHand(deck);
        var first = player.Hands[0].Cards[0];
        var second = player.Hands[0].Cards[1];
        var countBefore = deck.Cards.Count;

        var splitHand = player.Split(0);

        Assert.Equal(2, player.Hands.Count);
        Assert.Same(first, Assert.Single(player.Hands[0].Cards));
        Assert.Same(second, Assert.Single(splitHand.Cards));
        Assert.Same(splitHand, player.Hands[1]);
        Assert.Equal(countBefore, deck.Cards.Count);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void Split_InvalidIndex_Throws(int index)
    {
        var player = new Player("Alex", 100);
        Assert.Throws<ArgumentOutOfRangeException>(() => player.Split(index));
    }

    [Fact]
    public void Split_HandWithOneCard_Throws()
    {
        var player = new Player("Alex", 100);
        player.StartNewHand(new Deck());
        player.Split(0);
        Assert.Throws<InvalidOperationException>(() => player.Split(0));
    }

    [Fact]
    public void Split_AtMaximumHands_Throws()
    {
        var player = new Player("Alex", 100);
        var deck = new Deck();
        for (int i = 0; i < Player.MaximumHands; i++) player.StartNewHand(deck);
        Assert.Throws<InvalidOperationException>(() => player.Split(0));
    }
}
