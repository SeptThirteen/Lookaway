using System.Windows.Threading;
using Lookaway.Core;

namespace Lookaway.App.Services;

public sealed class ReminderRuntimeService : IDisposable
{
    private readonly ReminderScheduler _scheduler;
    private readonly DispatcherTimer _timer;
    private readonly AppErrorLogger _errorLogger;
    private readonly TimeSpan _defaultSnoozeDuration;

    public ReminderRuntimeService(
        ReminderScheduler scheduler,
        AppErrorLogger errorLogger,
        TimeSpan defaultSnoozeDuration)
    {
        _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        _errorLogger = errorLogger ?? throw new ArgumentNullException(nameof(errorLogger));
        if (defaultSnoozeDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(defaultSnoozeDuration));
        }

        _defaultSnoozeDuration = defaultSnoozeDuration;
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += OnTick;
        _scheduler.ReminderDue += OnReminderDue;
    }

    public event EventHandler? StatusChanged;
    public event EventHandler<ReminderDueEventArgs>? ReminderDue;

    public bool IsPaused => _scheduler.IsManuallyPaused;

    public string StatusText => IsPaused ? "提醒已暂停" : "提醒运行中";

    public TimeSpan ElapsedWork => _scheduler.ElapsedWork;

    public int WorkMinutes => (int)Math.Round(_scheduler.WorkDuration.TotalMinutes);

    public void Start()
    {
        _scheduler.Start();
        _timer.Start();
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Pause()
    {
        _scheduler.Pause();
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Resume()
    {
        _scheduler.Resume();
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    public void UpdateWorkMinutes(int workMinutes)
    {
        if (workMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workMinutes));
        }

        _scheduler.UpdateWorkDuration(TimeSpan.FromMinutes(workMinutes));
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTick;
        _scheduler.ReminderDue -= OnReminderDue;
    }

    public bool CompleteCurrentReminder()
    {
        return _scheduler.CompleteBreak();
    }

    public bool SnoozeCurrentReminder()
    {
        return _scheduler.Snooze(_defaultSnoozeDuration);
    }

    public bool SkipCurrentReminder()
    {
        return _scheduler.Skip();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        try
        {
            _scheduler.Tick();
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _errorLogger.Log("scheduler.tick", ex);
        }
    }

    private void OnReminderDue(object? sender, ReminderDueEventArgs e)
    {
        ReminderDue?.Invoke(this, e);
    }
}