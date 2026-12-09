using FinalTask.Equipment;

namespace FinalTask.Games;

public sealed class DiceGame : CasinoGameBase
{
    private Dice[] _dice = null!;

    public DiceGame(int diceCount, int minimum, int maximum)
        : base(ValidateCount(diceCount), minimum, maximum)
    {
    }

    protected override void FactoryMethod(int count, int minimum, int maximum)
    {
        var die = new Dice(minimum, maximum);
        _dice = new Dice[count];
        Array.Fill(_dice, die);
    }

    public override void PlayGame()
    {
        long player = Roll("Игрок");
        long computer = Roll("Компьютер");
        Finish(player.CompareTo(computer) switch
        {
            > 0 => GameResult.Win,
            < 0 => GameResult.Loss,
            _ => GameResult.Draw
        });
    }

    private long Roll(string name)
    {
        int[] rolls = Array.ConvertAll(_dice, die => die.Number);
        long total = rolls.Sum(number => (long)number);
        Console.WriteLine($"{name} — {string.Join(", ", rolls)} (сумма {total})");
        return total;
    }

    private static int ValidateCount(int count)
    {
        if (count < 1)
            throw new ArgumentOutOfRangeException(nameof(count), "Нужна хотя бы одна кость.");

        return count;
    }
}
