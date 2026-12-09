using System.Text;

namespace FinalTask.Storage;

public sealed class FileSystemSaveLoadService : ISaveLoadService<string>
{
    private readonly string _directory;

    public FileSystemSaveLoadService(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _directory = Path.GetFullPath(path);
    }

    public void SaveData(string data, string identifier)
    {
        ArgumentNullException.ThrowIfNull(data);
        string filePath = GetFilePath(identifier);
        string temporaryPath = Path.Combine(_directory, $"{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, Encoding.UTF8))
            {
                writer.Write(data);
                writer.Flush();
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, filePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TryRemoveTemporaryFile(temporaryPath);
            throw new IOException($"Не удалось сохранить файл «{Path.GetFileName(filePath)}».", exception);
        }
    }

    public string LoadData(string identifier)
    {
        string filePath = GetFilePath(identifier);
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private string GetFilePath(string identifier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);
        if (identifier.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-' && character != '_'))
            throw new ArgumentException("Введите имя файла без пути и расширения.", nameof(identifier));

        Directory.CreateDirectory(_directory);
        return Path.Combine(_directory, $"{identifier}.txt");
    }

    private static void TryRemoveTemporaryFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Основное исключение сохранения важнее ошибки очистки временного файла.
        }
    }
}
