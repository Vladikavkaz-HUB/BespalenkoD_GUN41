using FinalTask.Equipment;

namespace FinalTask.Games;

public sealed class Blackjack : CasinoGameBase
{
    private const int TargetScore = 21;
    private const int StandardDeckSize = 52;
    private readonly Queue<Card> _deck = new();
    private List<Card> _cards = null!;

    public Blackjack(int cardCount)
        : base(ValidateCardCount(cardCount))
    {
    }

    protected override void FactoryMethod(int count, int minimum, int maximum)
    {
        _cards = new List<Card>(count);
        foreach (CardRank rank in Enum.GetValues<CardRank>().Reverse())
        {
            foreach (CardSuit suit in Enum.GetValues<CardSuit>())
            {
                _cards.Add(new Card(suit, rank));
                if (_cards.Count == count)
                    return;
            }
        }
    }

    public override void PlayGame()
    {
        Shuffle();
        var player = new List<Card> { _deck.Dequeue(), _deck.Dequeue() };
        var computer = new List<Card> { _deck.Dequeue(), _deck.Dequeue() };

        while (true)
        {
            int playerScore = CalculateScore(player);
            int computerScore = CalculateScore(computer);
            Console.WriteLine($"Игрок — {string.Join(", ", player)} ({playerScore})");
            Console.WriteLine($"Компьютер — {string.Join(", ", computer)} ({computerScore})");

            GameResult? result = Resolve(playerScore, computerScore, _deck.Count >= 2);
            if (result.HasValue)
            {
                Finish(result.Value);
                return;
            }

            Console.WriteLine("Равный счёт. Каждому по одной карте.");
            player.Add(_deck.Dequeue());
            computer.Add(_deck.Dequeue());
        }
    }

    internal static int CalculateScore(IEnumerable<Card> hand)
    {
        int score = 0;
        int aces = 0;
        foreach (Card card in hand)
        {
            if (card.Rank == CardRank.Ace)
                aces++;

            score += card.Rank == CardRank.Ace ? 11 : Math.Min((int)card.Rank, 10);
        }

        while (score > TargetScore && aces > 0)
        {
            score -= 10;
            aces--;
        }

        return score;
    }

    internal static GameResult? Resolve(int player, int computer, bool canDealPair)
    {
        if (player > TargetScore && computer > TargetScore)
            return GameResult.Draw;
        if (player > TargetScore)
            return GameResult.Loss;
        if (computer > TargetScore)
            return GameResult.Win;
        if (player != computer)
            return player > computer ? GameResult.Win : GameResult.Loss;

        return player < TargetScore && canDealPair ? null : GameResult.Draw;
    }

    private void Shuffle()
    {
        Card[] cards = _cards.ToArray();
        Random.Shared.Shuffle(cards.AsSpan());
        _deck.Clear();
        foreach (Card card in cards)
            _deck.Enqueue(card);
    }

    private static int ValidateCardCount(int cardCount)
    {
        if (cardCount is < 4 or > StandardDeckSize)
            throw new ArgumentOutOfRangeException(nameof(cardCount), "В колоде должно быть от 4 до 52 карт.");

        return cardCount;
    }
}
