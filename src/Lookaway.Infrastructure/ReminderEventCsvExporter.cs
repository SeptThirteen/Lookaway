using System.Text;
using System.Text.Json;
using Lookaway.Core;

namespace Lookaway.Infrastructure;

public sealed class ReminderEventCsvExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new();

    public void Export(string logPath, string csvPath, DateTimeOffset? from = null, DateTimeOffset? to = null)
    {
        if (string.IsNullOrWhiteSpace(logPath))
        {
            throw new ArgumentException("Log path is required.", nameof(logPath));
        }

        if (string.IsNullOrWhiteSpace(csvPath))
        {
            throw new ArgumentException("CSV path is required.", nameof(csvPath));
        }

        var records = ReadRecords(logPath)
            .Where(r => from is null || r.OccurredAt >= from.Value)
            .Where(r => to is null || r.OccurredAt <= to.Value)
            .OrderBy(r => r.OccurredAt)
            .ToList();

        var directory = Path.GetDirectoryName(csvPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var builder = new StringBuilder();
        builder.AppendLine("occurredAt,reason,action");
        foreach (var item in records)
        {
            builder.AppendLine($"{Escape(item.OccurredAt.ToString("O"))},{Escape(item.Reason)},{Escape(item.Action)}");
        }

        File.WriteAllText(csvPath, builder.ToString(), Encoding.UTF8);
    }

    private static IEnumerable<ReminderEventRecord> ReadRecords(string path)
    {
        if (!File.Exists(path))
        {
            return Enumerable.Empty<ReminderEventRecord>();
        }

        var result = new List<ReminderEventRecord>();
        foreach (var line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                var record = JsonSerializer.Deserialize<ReminderEventRecord>(line, JsonOptions);
                if (record is not null)
                {
                    result.Add(record);
                }
            }
            catch (JsonException)
            {
                // Skip invalid line and keep exporting the rest.
            }
        }

        return result;
    }

    private static string Escape(string value)
    {
        var escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }
}