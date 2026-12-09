using System.Text;
using System.Text.Json;
using FinalTask.Casino;
using FinalTask.Storage;

namespace FinalTask;

internal static class Program
{
    private static int Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        string? profileDirectory = Environment.GetEnvironmentVariable("FINAL_TASK_PROFILE_DIR");
        string directory = string.IsNullOrWhiteSpace(profileDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FinalTask")
            : profileDirectory;

        try
        {
            IGame casino = new Casino.Casino(new FileSystemSaveLoadService(directory));
            casino.StartGame();
            return 0;
        }
        catch (JsonException)
        {
            Console.Error.WriteLine($"Не удалось прочитать профиль «{Path.Combine(directory, "profile.txt")}».");
            return 1;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Ошибка доступа к профилю — {exception.Message}");
            return 1;
        }
    }
}
