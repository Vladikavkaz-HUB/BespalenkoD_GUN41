namespace FinalTask.Equipment;

public readonly struct Dice
{
    private readonly int _min;
    private readonly int _max;

    public Dice(int min, int max)
    {
        if (min < 1)
            throw new WrongDiceNumberException(min, 1, int.MaxValue);
        if (max < min)
            throw new WrongDiceNumberException(max, min, int.MaxValue);

        _min = min;
        _max = max;
    }

    // Длинная верхняя граница позволяет включить int.MaxValue в диапазон броска.
    public int Number => (int)Random.Shared.NextInt64(_min, (long)_max + 1);
}
