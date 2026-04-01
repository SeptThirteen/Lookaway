using System.Text.Json;
using Lookaway.Core;

namespace Lookaway.Infrastructure;

public sealed class FileReminderEventStore : IReminderEventStore
{
    private static readonly JsonSerializerOptions JsonOptions = new();

    private readonly string _filePath;
    private readonly IReminderEventStore _fallbackStore;

    public FileReminderEventStore(string filePath, IReminderEventStore? fallbackStore = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path is required.", nameof(filePath));
        }

        _filePath = filePath;
        _fallbackStore = fallbackStore ?? new InMemoryReminderEventStore();
    }

    public void Add(ReminderEventRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var line = JsonSerializer.Serialize(record, JsonOptions);
            File.AppendAllText(_filePath, line + Environment.NewLine);
        }
        catch
        {
            _fallbackStore.Add(record);
        }
    }
}