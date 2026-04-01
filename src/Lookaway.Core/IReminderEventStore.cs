namespace Lookaway.Core;

public interface IReminderEventStore
{
    void Add(ReminderEventRecord record);
}