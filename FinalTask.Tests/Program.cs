using System.Diagnostics;
using System.Text;
using System.Text.Json;
using FinalTask.Casino;
using FinalTask.Equipment;
using FinalTask.Games;
using FinalTask.Storage;
using CasinoGame = FinalTask.Casino.Casino;

namespace FinalTask.Tests;

internal static class Program
{
    private static int Main()
    {
        (string Name, Action Run)[] checks =
        [
            ("Dice: inclusive bounds and Int32 maximum", CheckDiceBounds),
            ("Constructors: invalid settings are rejected", CheckConstructors),
            ("Cards: ace and court card values", CheckCardScoring),
            ("Blackjack: results, busts and tied hands", CheckBlackjackResults),
            ("Rounds: correct events and reusable decks", CheckRoundEvents),
            ("Storage: missing directory, UTF-8 and replacement", CheckStorage),
            ("Console: new profile, blackjack, save and exit", CheckFirstRun),
            ("Console: relaunch, load and dice", CheckRelaunch),
            ("Executable: blackjack and dice across two process launches", CheckExecutable),
            ("Bank: win, loss, draw and maximum", CheckBank),
            ("Console: win, loss and draw settle and save the wager", CheckRoundBalances),
            ("Console: cap and casino insolvency notice", CheckOverflow),
            ("Console: empty bank after game selection", CheckZeroBank),
            ("Console: oversized saved bank and bar message", CheckBar),
            ("Console: EOF and broken profile", CheckIncompleteInput)
        ];

        int passed = 0;
        foreach (var check in checks)
        {
            try
            {
                check.Run();
                passed++;
                Console.WriteLine($"PASS {check.Name}");
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"FAIL {check.Name}: {exception.Message}");
            }
        }

        Console.WriteLine($"{passed}/{checks.Length} passed.");
        return passed == checks.Length ? 0 : 1;
    }

    private static void CheckDiceBounds()
    {
        var die = new Dice(2, 6);
        for (int roll = 0; roll < 200; roll++)
            Assert(die.Number is >= 2 and <= 6, "Roll outside the inclusive bounds.");

        Equal(6, new Dice(6, 6).Number);
        Equal(int.MaxValue, new Dice(int.MaxValue, int.MaxValue).Number);
    }

    private static void CheckConstructors()
    {
        string message = Throws<WrongDiceNumberException>(() => _ = new Dice(0, 6)).Message;
        Contains(message, "0", "1", int.MaxValue.ToString());
        Contains(Throws<WrongDiceNumberException>(() => _ = new Dice(6, 2)).Message, "2", "6");
        Throws<WrongDiceNumberException>(() => _ = new DiceGame(2, 1, 0));
        Throws<ArgumentOutOfRangeException>(() => _ = new DiceGame(0, 1, 6));
        Throws<ArgumentOutOfRangeException>(() => _ = new Blackjack(3));
        Throws<ArgumentOutOfRangeException>(() => _ = new Blackjack(53));
    }

    private static void CheckCardScoring()
    {
        Equal(21, Blackjack.CalculateScore(Hand(CardRank.Ace, CardRank.Queen)));
        Equal(12, Blackjack.CalculateScore(Hand(CardRank.Ace, CardRank.Ace)));
        Equal(21, Blackjack.CalculateScore(Hand(CardRank.Ace, CardRank.Ace, CardRank.Nine)));
        Equal(19, Blackjack.CalculateScore(Hand(CardRank.Ace, CardRank.King, CardRank.Eight)));
        Equal(30, Blackjack.CalculateScore(Hand(CardRank.Jack, CardRank.Queen, CardRank.King)));
        Equal("Ace of Diamonds", new Card(CardSuit.Diamonds, CardRank.Ace).ToString());
    }

    private static void CheckBlackjackResults()
    {
        Equal<GameResult?>(GameResult.Win, Blackjack.Resolve(21, 22, true));
        Equal<GameResult?>(GameResult.Loss, Blackjack.Resolve(22, 21, true));
        Equal<GameResult?>(GameResult.Win, Blackjack.Resolve(19, 18, true));
        Equal<GameResult?>(GameResult.Loss, Blackjack.Resolve(16, 20, true));
        Equal<GameResult?>(GameResult.Draw, Blackjack.Resolve(23, 24, true));
        Equal<GameResult?>(GameResult.Draw, Blackjack.Resolve(21, 21, true));
        Equal<GameResult?>(null, Blackjack.Resolve(18, 18, true));
        Equal<GameResult?>(GameResult.Draw, Blackjack.Resolve(18, 18, false));
    }

    private static void CheckRoundEvents()
    {
        var blackjack = new Blackjack(52);
        int notifications = 0;
        blackjack.OnWin += () => notifications++;
        blackjack.OnLoose += () => notifications++;
        blackjack.OnDraw += () => notifications++;
        Capture("", () =>
        {
            for (int round = 0; round < 100; round++)
                blackjack.PlayGame();
        });
        Equal(100, notifications);

        var diceGame = new DiceGame(2, int.MaxValue, int.MaxValue);
        notifications = 0;
        diceGame.OnDraw += () => notifications++;
        Contains(Capture("", diceGame.PlayGame), "сумма 4294967294", "ничья");
        Equal(1, notifications);
    }

    private static void CheckStorage()
    {
        InTemporaryDirectory(directory =>
        {
            string nestedDirectory = Path.Combine(directory, "nested");
            var storage = new FileSystemSaveLoadService(nestedDirectory);
            Throws<FileNotFoundException>(() => storage.LoadData("profile"));
            Assert(Directory.Exists(nestedDirectory), "Load did not create its directory.");
            storage.SaveData("Имя игрока — Алеся", "profile");
            Equal("Имя игрока — Алеся", storage.LoadData("profile"));
            storage.SaveData("Новые данные", "profile");
            Equal("Новые данные", storage.LoadData("profile"));
            Equal(1, Directory.GetFiles(nestedDirectory).Length);
            Throws<ArgumentException>(() => storage.LoadData("../profile"));
        });
    }

    private static void CheckFirstRun()
    {
        InTemporaryDirectory(directory =>
        {
            var storage = new FileSystemSaveLoadService(directory);
            string output = Capture("\nИрина\n0\n1\nнет\n0\n101\n10\n", new CasinoGame(storage).StartGame);
            InOrder(output, "Добро пожаловать", "Введите имя", "Имя не может быть пустым", "Выберите игру",
                "Введите 1 или 2", "Ставка", "Недопустимая ставка", "Ставка компьютера — 10", "Компьютер —",
                "Результат", "До встречи", "Профиль сохранён");
            PlayerProfile profile = ReadProfile(storage);
            Equal("Ирина", profile.Name);
            CheckSavedBalance(output, profile, 100, 10);
        });
    }

    private static void CheckRelaunch()
    {
        InTemporaryDirectory(directory =>
        {
            var storage = new FileSystemSaveLoadService(directory);
            Capture("Ирина\n1\n10\n", new CasinoGame(storage).StartGame);
            PlayerProfile previous = ReadProfile(storage);

            var reopenedStorage = new FileSystemSaveLoadService(directory);
            string output = Capture("2\n1\n", new CasinoGame(reopenedStorage).StartGame);
            InOrder(output, "Добро пожаловать", "Профиль загружен", $"Банк — {previous.Bank}",
                "Выберите игру", "Ставка компьютера — 1", "сумма", "Результат", "До встречи", "Профиль сохранён");
            Assert(!output.Contains("Введите имя", StringComparison.Ordinal), "Relaunch asked for a new name.");
            CheckSavedBalance(output, ReadProfile(reopenedStorage), previous.Bank, 1);
        });
    }

    private static void CheckBank()
    {
        var profile = new PlayerProfile("Ирина", 100);
        Equal(115L, profile.Settle(GameResult.Win, 15, out _).Bank);
        Equal(85L, profile.Settle(GameResult.Loss, 15, out _).Bank);
        Equal(100L, profile.Settle(GameResult.Draw, 15, out _).Bank);
        Equal(0L, profile.Settle(GameResult.Loss, 100, out _).Bank);
        Throws<ArgumentOutOfRangeException>(() => profile.Settle(GameResult.Win, 101, out _));
    }

    private static void CheckExecutable()
    {
        InTemporaryDirectory(directory =>
        {
            var storage = new FileSystemSaveLoadService(directory);
            string first = RunExecutable(directory, "\nИрина\n0\n1\nнет\n0\n101\n10\n");
            InOrder(first, "Введите имя", "Имя не может быть пустым", "Выберите игру", "Введите 1 или 2", "Ставка");
            Equal(3, first.Split("Недопустимая ставка.", StringSplitOptions.None).Length - 1);
            InOrder(first, "Ставка компьютера — 10", "Компьютер —", "Результат", "До встречи", "Профиль сохранён");
            PlayerProfile profile = ReadProfile(storage);
            Equal("Ирина", profile.Name);
            CheckSavedBalance(first, profile, 100, 10);

            string second = RunExecutable(directory, "2\n1\n");
            InOrder(second, "Профиль загружен", $"Банк — {profile.Bank}", "Выберите игру",
                "Ставка компьютера — 1", "сумма", "Результат", "До встречи", "Профиль сохранён");
            Assert(!second.Contains("Введите имя", StringComparison.Ordinal), "Relaunch asked for a new name.");
            CheckSavedBalance(second, ReadProfile(storage), profile.Bank, 1);
        });
    }

    private static void CheckRoundBalances()
    {
        InTemporaryDirectory(directory =>
        {
            var storage = new FileSystemSaveLoadService(directory);
            (GameResult Result, string Message, long Balance)[] cases =
            [
                (GameResult.Win, "победа", 107),
                (GameResult.Loss, "поражение", 93),
                (GameResult.Draw, "ничья", 100)
            ];
            foreach (var (result, message, balance) in cases)
            {
                WriteProfile(storage, 100);
                var casino = new CasinoGame(storage, new FixedOutcomeGame(result), new DiceGame(2, 1, 6));
                string output = Capture("1\n7\n", casino.StartGame);
                InOrder(output, $"Результат — {message}.", $"Итоговый банк — {balance} фишек.", "Профиль сохранён");
                Equal(balance, ReadProfile(storage).Bank);
            }
        });
    }

    private static void CheckOverflow()
    {
        InTemporaryDirectory(directory =>
        {
            var storage = new FileSystemSaveLoadService(directory);
            WriteProfile(storage, int.MaxValue - 1L);
            var casino = new CasinoGame(storage, new FixedOutcomeGame(GameResult.Win), new DiceGame(2, 1, 6));
            string output = Capture("1\n4\n", casino.StartGame);
            InOrder(output, "Вы разорили казино", "Превышение лимита банка — 3 фишек", "Профиль сохранён");
            Equal((long)int.MaxValue, ReadProfile(storage).Bank);
        });
    }

    private static void CheckZeroBank()
    {
        InTemporaryDirectory(directory =>
        {
            var storage = new FileSystemSaveLoadService(directory);
            WriteProfile(storage, 0);
            string output = Capture("2\n", new CasinoGame(storage).StartGame);
            InOrder(output, "Выберите игру", "No money? Kicked!", "Профиль сохранён");
            Assert(!output.Contains("Ставка (", StringComparison.Ordinal), "A wager was offered with an empty bank.");
            Equal(0L, ReadProfile(storage).Bank);
        });
    }

    private static void CheckBar()
    {
        InTemporaryDirectory(directory =>
        {
            var storage = new FileSystemSaveLoadService(directory);
            long previous = (long)int.MaxValue + 101;
            WriteProfile(storage, previous);
            var casino = new CasinoGame(storage, new Blackjack(52), new DiceGame(2, 1, 1));
            string output = Capture("2\n1\n", casino.StartGame);
            InOrder(output, "You wasted half of your bank money in casino’s bar", $"Банк — {previous / 2}", "ничья");
            Equal(previous / 2, ReadProfile(storage).Bank);
        });
    }

    private static void CheckIncompleteInput()
    {
        InTemporaryDirectory(directory =>
        {
            var storage = new FileSystemSaveLoadService(directory);
            Capture("Ирина\n2\n", new CasinoGame(storage).StartGame);
            Throws<FileNotFoundException>(() => storage.LoadData("profile"));

            const string damagedProfile = """{"Name":"Ирина"}""";
            storage.SaveData(damagedProfile, "profile");
            Throws<JsonException>(() => Capture("", new CasinoGame(storage).StartGame));
            Equal(damagedProfile, storage.LoadData("profile"));
        });
    }

    private static Card[] Hand(params CardRank[] ranks) =>
        Array.ConvertAll(ranks, rank => new Card(CardSuit.Hearts, rank));

    private static PlayerProfile ReadProfile(ISaveLoadService<string> storage) =>
        JsonSerializer.Deserialize<PlayerProfile>(storage.LoadData("profile"))!;

    private static void WriteProfile(ISaveLoadService<string> storage, long bank) =>
        storage.SaveData(JsonSerializer.Serialize(new PlayerProfile("Ирина", bank)), "profile");

    private static void CheckSavedBalance(string output, PlayerProfile profile, long previous, int bet)
    {
        long expected = output.Contains("Результат — победа.", StringComparison.Ordinal) ? previous + bet
            : output.Contains("Результат — поражение.", StringComparison.Ordinal) ? previous - bet
            : previous;
        Equal(expected, profile.Bank);
        Contains(output, $"Итоговый банк — {profile.Bank} фишек.");
    }

    private static string Capture(string input, Action action)
    {
        TextReader previousInput = Console.In;
        TextWriter previousOutput = Console.Out;
        using var reader = new StringReader(input);
        using var writer = new StringWriter();
        try
        {
            Console.SetIn(reader);
            Console.SetOut(writer);
            action();
            return writer.ToString();
        }
        finally
        {
            Console.SetIn(previousInput);
            Console.SetOut(previousOutput);
        }
    }

    private static string RunExecutable(string profileDirectory, string input)
    {
        string fileName = OperatingSystem.IsWindows() ? "FinalTask.exe" : "FinalTask";
        var startInfo = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, fileName))
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        startInfo.Environment["FINAL_TASK_PROFILE_DIR"] = profileDirectory;

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("The game process did not start.");
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        process.StandardInput.Write(input);
        process.StandardInput.Close();
        if (!process.WaitForExit(15_000))
        {
            process.Kill();
            process.WaitForExit();
            throw new InvalidOperationException("The game did not exit after reading the scripted input.");
        }

        string errorText = error.GetAwaiter().GetResult();
        Assert(process.ExitCode == 0, $"The game exited with code {process.ExitCode}: {errorText}");
        Equal("", errorText);
        return output.GetAwaiter().GetResult();
    }

    private static void InTemporaryDirectory(Action<string> action)
    {
        string path = Directory.CreateTempSubdirectory("final-task-tests-").FullName;
        try
        {
            action(path);
        }
        finally
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private static T Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    private static void InOrder(string text, params string[] parts)
    {
        int position = 0;
        foreach (string part in parts)
        {
            int index = text.IndexOf(part, position, StringComparison.Ordinal);
            Assert(index >= 0, $"Missing or out-of-order text: {part}");
            position = index + part.Length;
        }
    }

    private static void Contains(string text, params string[] parts)
    {
        foreach (string part in parts)
            Assert(text.Contains(part, StringComparison.Ordinal), $"Missing text: {part}");
    }

    private static void Equal<T>(T expected, T actual) =>
        Assert(EqualityComparer<T>.Default.Equals(expected, actual), $"Expected {expected}, got {actual}.");

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
