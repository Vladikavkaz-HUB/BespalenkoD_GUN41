using FinalTask.Games;

namespace FinalTask.Tests;

internal sealed class FixedOutcomeGame(GameResult result) : CasinoGameBase(1)
{
    protected override void FactoryMethod(int count, int minimum, int maximum)
    {
    }

    public override void PlayGame()
    {
        Finish(result);
    }
}
