namespace FinalTask.Games;

public abstract class CasinoGameBase
{
    protected CasinoGameBase(int count, int minimum = 1, int maximum = 6)
    {
        // Фабрики получают параметры напрямую, пока конструкторы конкретных игр ещё не завершились.
        FactoryMethod(count, minimum, maximum);
    }

    public event Action? OnWin;

    public event Action? OnLoose;

    public event Action? OnDraw;

    public abstract void PlayGame();

    protected abstract void FactoryMethod(int count, int minimum, int maximum);

    protected void OnWinInvoke() => OnWin?.Invoke();

    protected void OnLooseInvoke() => OnLoose?.Invoke();

    protected void OnDrawInvoke() => OnDraw?.Invoke();

    private protected void Finish(GameResult result)
    {
        switch (result)
        {
            case GameResult.Win:
                Console.WriteLine("Результат — победа.");
                OnWinInvoke();
                break;
            case GameResult.Loss:
                Console.WriteLine("Результат — поражение.");
                OnLooseInvoke();
                break;
            case GameResult.Draw:
                Console.WriteLine("Результат — ничья.");
                OnDrawInvoke();
                break;
        }
    }
}
