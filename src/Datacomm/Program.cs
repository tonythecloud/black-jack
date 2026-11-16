using System;

internal static class Program
{
    private const int StartingMoney = 1000;

    private static void Main()
    {
        Console.Write("Enter your name: ");
        string? name = Console.ReadLine();
        if (name is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            name = "Player";
        }

        Player player = new(name.Trim(), StartingMoney);
        Console.WriteLine($"Welcome, {player.Name}. You start with ${player.Money}.");

        while (player.Money > 0)
        {
            int? bet = ReadBet(player);
            if (bet is null)
            {
                return;
            }

            Deck deck = new();
            deck.Shuffle();
            Dealer dealer = new(deck);
            BlackJackGame game = new(player, dealer);

            game.PlaceBet(bet.Value);
            game.StartRound();
            Hand playerHand = new(deck);

            Console.WriteLine();
            DisplayHand($"{player.Name}'s hand", playerHand);
            DisplayDealerUpCard(dealer.Hand);

            if (!PlayPlayerTurn(playerHand, deck))
            {
                return;
            }

            if (playerHand.GetBlackJackValue() <= 21)
            {
                while (dealer.Hand.GetBlackJackValue() < 17)
                {
                    dealer.Hand.DrawCard(deck);
                }
            }

            DisplayHand("Dealer's hand", dealer.Hand);
            SettleRound(player, playerHand, dealer.Hand, bet.Value);
            game.EndRound();
            Console.WriteLine($"Bankroll: ${player.Money}");

            if (player.Money == 0 || !PlayAnotherRound())
            {
                break;
            }
        }

        if (player.Money == 0)
        {
            Console.WriteLine("You are out of money. Game over.");
        }

        Console.WriteLine("Thanks for playing!");
    }

    private static int? ReadBet(Player player)
    {
        while (true)
        {
            Console.Write($"Place your bet (1-${player.Money}): ");
            string? input = Console.ReadLine();
            if (input is null)
            {
                return null;
            }

            if (int.TryParse(input, out int bet) && bet > 0 && bet <= player.Money)
            {
                return bet;
            }

            Console.WriteLine($"Enter a whole number between 1 and {player.Money}.");
        }
    }

    private static bool PlayPlayerTurn(Hand hand, Deck deck)
    {
        while (hand.GetBlackJackValue() < 21)
        {
            Console.Write("Choose Hit or Stand (h/s): ");
            string? input = Console.ReadLine();
            if (input is null)
            {
                return false;
            }

            switch (input.Trim().ToLowerInvariant())
            {
                case "h":
                case "hit":
                    hand.DrawCard(deck);
                    DisplayHand("Your hand", hand);
                    break;
                case "s":
                case "stand":
                    return true;
                default:
                    Console.WriteLine("Please enter Hit or Stand.");
                    break;
            }
        }

        return true;
    }

    private static void DisplayHand(string label, Hand hand)
    {
        Console.WriteLine($"{label}: {string.Join(", ", hand.Cards)} (total: {hand.GetBlackJackValue()})");
    }

    private static void DisplayDealerUpCard(Hand hand)
    {
        Console.WriteLine($"Dealer shows: {hand.Cards[0]} (one card hidden)");
    }

    private static void SettleRound(Player player, Hand playerHand, Hand dealerHand, int bet)
    {
        int playerTotal = playerHand.GetBlackJackValue();
        int dealerTotal = dealerHand.GetBlackJackValue();
        bool playerNatural = IsNaturalBlackjack(playerHand);
        bool dealerNatural = IsNaturalBlackjack(dealerHand);

        if (playerNatural && dealerNatural)
        {
            Console.WriteLine("Both hands have a natural blackjack. It's a tie. Your bet is returned.");
            player.CollectWinnings(bet);
            return;
        }

        if (playerNatural)
        {
            Console.WriteLine("You win with a natural blackjack!");
            player.CollectWinnings(checked(bet * 2));
            return;
        }

        if (dealerNatural)
        {
            Console.WriteLine("Dealer wins with a natural blackjack.");
            return;
        }

        if (playerTotal > 21)
        {
            Console.WriteLine("You bust. Dealer wins.");
            return;
        }

        if (dealerTotal > 21 || playerTotal > dealerTotal)
        {
            Console.WriteLine("You win!");
            player.CollectWinnings(checked(bet * 2));
            return;
        }

        if (playerTotal == dealerTotal)
        {
            Console.WriteLine("It's a tie. Your bet is returned.");
            player.CollectWinnings(bet);
            return;
        }

        Console.WriteLine("Dealer wins.");
    }

    private static bool IsNaturalBlackjack(Hand hand)
    {
        return hand.Cards.Count == 2 && hand.GetBlackJackValue() == 21;
    }

    private static bool PlayAnotherRound()
    {
        while (true)
        {
            Console.Write("Play another round? (y/n): ");
            string? input = Console.ReadLine();
            if (input is null)
            {
                return false;
            }

            switch (input.Trim().ToLowerInvariant())
            {
                case "y":
                case "yes":
                    return true;
                case "n":
                case "no":
                    return false;
                default:
                    Console.WriteLine("Enter y or n.");
                    break;
            }
        }
    }
}
