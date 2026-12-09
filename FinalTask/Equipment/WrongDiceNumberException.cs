namespace FinalTask.Equipment;

public sealed class WrongDiceNumberException : Exception
{
    public WrongDiceNumberException(int number, int minimum, int maximum)
        : base($"Недопустимое значение кости {number}. Допустимый диапазон: [{minimum}, {maximum}].")
    {
    }
}
