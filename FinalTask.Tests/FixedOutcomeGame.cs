using FinalTask.Games;

namespace FinalTask.Tests;

internal sealed class FixedOutcomeGame(GameResult result) : CasinoGameBase(1)
{
    protected override void FactoryMethod(int count, int minimum, int maximum)
    {
    }

    public override void PlayGame()
    {
        switch (result)
        {
            case GameResult.Win:
                OnWinInvoke();
                break;
            case GameResult.Loss:
                OnLooseInvoke();
                break;
            case GameResult.Draw:
                OnDrawInvoke();
                break;
        }
    }
}
