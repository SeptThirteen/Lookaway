using Lookaway.Core;
using Lookaway.Infrastructure;

namespace Lookaway.Core.Tests;

public sealed class ReminderEventCsvExporterTests : IDisposable
{
    private readonly string _tempDirectory;

    public ReminderEventCsvExporterTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "Lookaway.Tests", Guid.NewGuid().ToString("N"));
    }

    [Fact]
    public void Export_WritesHeaderAndRows()
    {
        var logPath = Path.Combine(_tempDirectory, "events.jsonl");
        var csvPath = Path.Combine(_tempDirectory, "events.csv");
        var store = new FileReminderEventStore(logPath);
        var exporter = new ReminderEventCsvExporter();

        store.Add(new ReminderEventRecord(new DateTimeOffset(2026, 3, 31, 8, 0, 0, TimeSpan.Zero), "threshold_reached", "triggered"));
        store.Add(new ReminderEventRecord(new DateTimeOffset(2026, 3, 31, 8, 5, 0, TimeSpan.Zero), "threshold_reached", "completed"));

        exporter.Export(logPath, csvPath);

        Assert.True(File.Exists(csvPath));
        var lines = File.ReadAllLines(csvPath);
        Assert.Equal("occurredAt,reason,action", lines[0]);
        Assert.Equal(3, lines.Length);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}