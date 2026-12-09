using System.Text.Json;
using FinalTask.Games;
using FinalTask.Storage;

namespace FinalTask.Casino;

public sealed class Casino : IGame
{
    private const string ProfileId = "profile";
    private readonly ISaveLoadService<string> _storage;
    private readonly CasinoGameBase _blackjack;
    private readonly CasinoGameBase _diceGame;

    public Casino(ISaveLoadService<string> storage)
        : this(storage, new Blackjack(52), new DiceGame(2, 1, 6))
    {
    }

    internal Casino(ISaveLoadService<string> storage, CasinoGameBase blackjack, CasinoGameBase diceGame)
    {
        ArgumentNullException.ThrowIfNull(storage);
        _storage = storage;
        _blackjack = blackjack;
        _diceGame = diceGame;
    }

    public void StartGame()
    {
        Console.WriteLine("Добро пожаловать в Final Task!");
        PlayerProfile? profile = LoadOrCreateProfile();
        if (profile is null)
            return;

        if (profile.Bank > PlayerProfile.MaximumBank)
        {
            profile = profile with { Bank = Math.Min(profile.Bank / 2, PlayerProfile.MaximumBank) };
            Console.WriteLine("You wasted half of your bank money in casino’s bar");
        }

        Console.WriteLine($"Игрок — {profile.Name}. Банк — {profile.Bank} фишек.");
        CasinoGameBase? game = ChooseGame();
        if (game is null)
            return;

        if (profile.Bank == 0)
        {
            Console.WriteLine("No money? Kicked!");
        }
        else
        {
            int? bet = ReadBet(profile.Bank);
            if (bet is null)
                return;

            Console.WriteLine($"Ставка игрока — {bet.Value}. Ставка компьютера — {bet.Value}.");
            profile = profile.Settle(PlayRound(game), bet.Value, out long excess);
            if (excess > 0)
            {
                Console.WriteLine("Вы разорили казино! На его месте построят новое.");
                Console.WriteLine($"Превышение лимита банка — {excess} фишек.");
            }
        }

        Console.WriteLine($"Итоговый банк — {profile.Bank} фишек.");
        Console.WriteLine($"До встречи, {profile.Name}!");
        _storage.SaveData(JsonSerializer.Serialize(profile), ProfileId);
        Console.WriteLine("Профиль сохранён.");
    }

    private PlayerProfile? LoadOrCreateProfile()
    {
        try
        {
            var profile = JsonSerializer.Deserialize<PlayerProfile>(_storage.LoadData(ProfileId));
            if (profile is null || string.IsNullOrWhiteSpace(profile.Name) || profile.Bank < 0)
                throw new JsonException("В профиле отсутствует имя или указан недопустимый баланс.");

            Console.WriteLine("Профиль загружен.");
            return profile;
        }
        catch (FileNotFoundException)
        {
            while (true)
            {
                Console.Write("Введите имя: ");
                string? name = Console.ReadLine();
                if (name is null)
                    return null;
                if (!string.IsNullOrWhiteSpace(name))
                    return new PlayerProfile(name.Trim(), PlayerProfile.StartingBank);

                Console.WriteLine("Имя не может быть пустым.");
            }
        }
    }

    private CasinoGameBase? ChooseGame()
    {
        while (true)
        {
            Console.Write("Выберите игру (1 — блэкджек, 2 — кости): ");
            switch (Console.ReadLine()?.Trim())
            {
                case "1":
                    return _blackjack;
                case "2":
                    return _diceGame;
                case null:
                    return null;
                default:
                    Console.WriteLine("Введите 1 или 2.");
                    break;
            }
        }
    }

    private static int? ReadBet(long bank)
    {
        while (true)
        {
            Console.Write($"Ставка (от 1 до {bank}): ");
            string? input = Console.ReadLine();
            if (input is null)
                return null;
            if (int.TryParse(input, out int bet) && bet >= 1 && bet <= bank)
                return bet;

            Console.WriteLine("Недопустимая ставка.");
        }
    }

    private static GameResult PlayRound(CasinoGameBase game)
    {
        GameResult? result = null;
        void RecordWin() => result = GameResult.Win;
        void RecordLoss() => result = GameResult.Loss;
        void RecordDraw() => result = GameResult.Draw;

        game.OnWin += RecordWin;
        game.OnLoose += RecordLoss;
        game.OnDraw += RecordDraw;
        try
        {
            game.PlayGame();
            return result ?? throw new InvalidOperationException("Игра завершилась без результата.");
        }
        finally
        {
            game.OnWin -= RecordWin;
            game.OnLoose -= RecordLoss;
            game.OnDraw -= RecordDraw;
        }
    }
}
