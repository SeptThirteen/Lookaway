namespace Lookaway.Core;

public sealed class ReminderEventRecord
{
    public ReminderEventRecord(DateTimeOffset occurredAt, string reason, string action)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required.", nameof(reason));
        }

        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Action is required.", nameof(action));
        }

        OccurredAt = occurredAt;
        Reason = reason;
        Action = action;
    }

    public DateTimeOffset OccurredAt { get; }

    public string Reason { get; }

    public string Action { get; }
}