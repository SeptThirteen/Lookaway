using System.IO;

namespace Lookaway.App.Services;

public sealed class AppErrorLogger
{
    private readonly string _filePath;

    public AppErrorLogger(string filePath)
    {
        _filePath = filePath;
    }

    public void Log(string module, Exception exception)
    {
        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var line = $"{DateTimeOffset.Now:O}\t{module}\t{exception.GetType().Name}\t{exception.Message}";
            File.AppendAllText(_filePath, line + Environment.NewLine);
        }
        catch
        {
            // Keep logging failure from crashing the app.
        }
    }
}