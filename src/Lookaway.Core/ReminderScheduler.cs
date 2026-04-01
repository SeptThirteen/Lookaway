namespace Lookaway.Core;

public sealed class ReminderScheduler
{
    public const string ThresholdReachedReason = "threshold_reached";
    public const string SnoozedReplayReason = "snoozed_replay";
    public const string DeferredFullscreenReason = "deferred_fullscreen";
    public const string TriggeredAction = "triggered";
    public const string DeferredAction = "deferred";

    private TimeSpan _workDuration;
    private readonly TimeSpan _idlePauseThreshold;
    private readonly IClock _clock;
    private readonly IActivityStateProvider _activityStateProvider;
    private readonly IDoNotDisturbGuard _doNotDisturbGuard;
    private readonly IReminderEventStore _eventStore;

    private DateTimeOffset? _lastTickAt;
    private DateTimeOffset? _snoozedUntil;
    private string? _activeTriggerReason;
    private bool _hasDeferredFullscreenReminder;
    private bool _isStarted;
    private bool _isManuallyPaused;
    private bool _hasPendingReminder;

    public ReminderScheduler(
        TimeSpan workDuration,
        TimeSpan idlePauseThreshold,
        IClock clock,
        IActivityStateProvider activityStateProvider,
        IDoNotDisturbGuard? doNotDisturbGuard = null,
        IReminderEventStore? eventStore = null)
    {
        if (workDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(workDuration));
        }

        if (idlePauseThreshold < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(idlePauseThreshold));
        }

        _workDuration = workDuration;
        _idlePauseThreshold = idlePauseThreshold;
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _activityStateProvider = activityStateProvider ?? throw new ArgumentNullException(nameof(activityStateProvider));
        _doNotDisturbGuard = doNotDisturbGuard ?? new NoOpDoNotDisturbGuard();
        _eventStore = eventStore ?? new InMemoryReminderEventStore();
    }

    public TimeSpan ElapsedWork { get; private set; }

    public TimeSpan WorkDuration => _workDuration;

    public bool IsStarted => _isStarted;

    public bool IsManuallyPaused => _isManuallyPaused;

    public bool HasPendingReminder => _hasPendingReminder;

    public event EventHandler<ReminderDueEventArgs>? ReminderDue;

    public void Start()
    {
        if (_isStarted)
        {
            return;
        }

        _isStarted = true;
        _isManuallyPaused = false;
        _hasPendingReminder = false;
        _snoozedUntil = null;
        _activeTriggerReason = null;
        _hasDeferredFullscreenReminder = false;
        _lastTickAt = _clock.UtcNow;
    }

    public void Pause()
    {
        if (!_isStarted || _isManuallyPaused)
        {
            return;
        }

        Tick();
        _isManuallyPaused = true;
    }

    public void Resume()
    {
        if (!_isStarted || !_isManuallyPaused)
        {
            return;
        }

        _isManuallyPaused = false;
        _lastTickAt = _clock.UtcNow;
    }

    public void Reset()
    {
        ElapsedWork = TimeSpan.Zero;
        _isStarted = false;
        _isManuallyPaused = false;
        _hasPendingReminder = false;
        _snoozedUntil = null;
        _activeTriggerReason = null;
        _hasDeferredFullscreenReminder = false;
        _lastTickAt = null;
    }

    public bool CompleteBreak()
    {
        return TryHandleAction(ReminderActionResult.Completed, snoozeDuration: null);
    }

    public bool Snooze(TimeSpan snoozeDuration)
    {
        if (snoozeDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(snoozeDuration));
        }

        return TryHandleAction(ReminderActionResult.Snoozed, snoozeDuration);
    }

    public bool Skip()
    {
        return TryHandleAction(ReminderActionResult.Skipped, snoozeDuration: null);
    }

    public void UpdateWorkDuration(TimeSpan workDuration)
    {
        if (workDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(workDuration));
        }

        _workDuration = workDuration;
    }

    public void Tick()
    {
        if (!_isStarted)
        {
            return;
        }

        var now = _clock.UtcNow;
        if (_lastTickAt is null)
        {
            _lastTickAt = now;
            return;
        }

        var delta = now - _lastTickAt.Value;
        _lastTickAt = now;
        if (delta <= TimeSpan.Zero)
        {
            return;
        }

        if (_isManuallyPaused || _hasPendingReminder)
        {
            return;
        }

        if (_hasDeferredFullscreenReminder)
        {
            if (_doNotDisturbGuard.ShouldDeferReminder())
            {
                return;
            }

            _hasDeferredFullscreenReminder = false;
            RaiseReminder(DeferredFullscreenReason, now);
            return;
        }

        if (_snoozedUntil is not null)
        {
            if (now < _snoozedUntil.Value)
            {
                return;
            }

            _snoozedUntil = null;
            RaiseReminder(SnoozedReplayReason, now);
            return;
        }

        var pauseByIdle = _idlePauseThreshold > TimeSpan.Zero && _activityStateProvider.GetIdleDuration() >= _idlePauseThreshold;
        if (pauseByIdle)
        {
            return;
        }

        ElapsedWork += delta;
        if (ElapsedWork < _workDuration)
        {
            return;
        }

        if (_doNotDisturbGuard.ShouldDeferReminder())
        {
            DeferReminderByFullscreen(now);
            return;
        }

        RaiseReminder(ThresholdReachedReason, now);
    }

    private void DeferReminderByFullscreen(DateTimeOffset now)
    {
        if (_hasDeferredFullscreenReminder)
        {
            return;
        }

        _hasDeferredFullscreenReminder = true;
        _eventStore.Add(new ReminderEventRecord(now, DeferredFullscreenReason, DeferredAction));
    }

    private bool TryHandleAction(ReminderActionResult action, TimeSpan? snoozeDuration)
    {
        if (!_isStarted || !_hasPendingReminder || string.IsNullOrWhiteSpace(_activeTriggerReason))
        {
            return false;
        }

        var now = _clock.UtcNow;
        _eventStore.Add(new ReminderEventRecord(now, _activeTriggerReason, ToActionText(action)));

        _hasPendingReminder = false;
        _lastTickAt = now;

        if (action == ReminderActionResult.Snoozed)
        {
            _snoozedUntil = now + snoozeDuration!.Value;
            return true;
        }

        ElapsedWork = TimeSpan.Zero;
        _snoozedUntil = null;
        _activeTriggerReason = null;
        return true;
    }

    private void RaiseReminder(string reason, DateTimeOffset now)
    {
        _hasPendingReminder = true;
        _activeTriggerReason = reason;
        _eventStore.Add(new ReminderEventRecord(now, reason, TriggeredAction));
        ReminderDue?.Invoke(this, new ReminderDueEventArgs(reason, ElapsedWork));
    }

    private static string ToActionText(ReminderActionResult action)
    {
        return action switch
        {
            ReminderActionResult.Completed => "completed",
            ReminderActionResult.Snoozed => "snoozed",
            ReminderActionResult.Skipped => "skipped",
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
    }
}