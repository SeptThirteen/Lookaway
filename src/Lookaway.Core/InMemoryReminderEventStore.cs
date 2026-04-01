namespace Lookaway.Core;

public sealed class InMemoryReminderEventStore : IReminderEventStore
{
    private readonly List<ReminderEventRecord> _records = new();

    public IReadOnlyList<ReminderEventRecord> Records => _records;

    public void Add(ReminderEventRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        _records.Add(record);
    }
}