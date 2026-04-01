namespace Lookaway.Core;

public sealed class ReminderDueEventArgs : EventArgs
{
    public ReminderDueEventArgs(string reason, TimeSpan elapsedWork)
    {
        Reason = reason;
        ElapsedWork = elapsedWork;
    }

    public string Reason { get; }

    public TimeSpan ElapsedWork { get; }
}