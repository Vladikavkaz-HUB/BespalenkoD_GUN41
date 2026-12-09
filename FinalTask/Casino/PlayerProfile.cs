using System.Text.Json.Serialization;
using FinalTask.Games;

namespace FinalTask.Casino;

internal sealed record PlayerProfile([property: JsonRequired] string Name, [property: JsonRequired] long Bank)
{
    internal const int StartingBank = 100;
    internal const int MaximumBank = int.MaxValue;

    internal PlayerProfile Settle(GameResult result, int bet, out long excess)
    {
        if (bet < 1 || bet > Bank)
            throw new ArgumentOutOfRangeException(nameof(bet));

        long total = result switch
        {
            GameResult.Win => Bank + bet,
            GameResult.Loss => Bank - bet,
            _ => Bank
        };
        excess = Math.Max(0, total - MaximumBank);
        return this with { Bank = Math.Min(total, MaximumBank) };
    }
}
