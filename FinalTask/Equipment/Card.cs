namespace FinalTask.Equipment;

public readonly struct Card
{
    public Card(CardSuit suit, CardRank rank)
    {
        if (!Enum.IsDefined(suit))
            throw new ArgumentOutOfRangeException(nameof(suit));
        if (!Enum.IsDefined(rank))
            throw new ArgumentOutOfRangeException(nameof(rank));

        Suit = suit;
        Rank = rank;
    }

    public CardSuit Suit { get; }

    public CardRank Rank { get; }

    public override string ToString() => $"{Rank} of {Suit}";
}
