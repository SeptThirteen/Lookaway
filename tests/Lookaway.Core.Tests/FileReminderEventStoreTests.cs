using System.Text.Json;
using Lookaway.Core;
using Lookaway.Infrastructure;

namespace Lookaway.Core.Tests;

public sealed class FileReminderEventStoreTests : IDisposable
{
    private readonly string _tempDirectory;

    public FileReminderEventStoreTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "Lookaway.Tests", Guid.NewGuid().ToString("N"));
    }

    [Fact]
    public void Add_PersistsJsonLine()
    {
        var filePath = Path.Combine(_tempDirectory, "events.jsonl");
        var store = new FileReminderEventStore(filePath);
        var now = DateTimeOffset.UtcNow;
        var record = new ReminderEventRecord(now, "threshold_reached", "triggered");

        store.Add(record);

        Assert.True(File.Exists(filePath));
        var lines = File.ReadAllLines(filePath);
        Assert.Single(lines);

        var restored = JsonSerializer.Deserialize<ReminderEventRecord>(lines[0]);
        Assert.NotNull(restored);
        Assert.Equal(record.Reason, restored!.Reason);
        Assert.Equal(record.Action, restored.Action);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}