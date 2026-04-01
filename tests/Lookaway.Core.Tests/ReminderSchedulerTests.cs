using Lookaway.Core;

namespace Lookaway.Core.Tests;

public sealed class ReminderSchedulerTests
{
    [Fact]
    public void Tick_TriggersReminderOnce_WhenWorkDurationReached()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var activity = new FakeActivityStateProvider();
        var scheduler = new ReminderScheduler(
            workDuration: TimeSpan.FromMinutes(2),
            idlePauseThreshold: TimeSpan.FromSeconds(60),
            clock,
            activity);

        var reasons = new List<string>();
        scheduler.ReminderDue += (_, e) => reasons.Add(e.Reason);

        scheduler.Start();

        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        Assert.Single(reasons);
        Assert.Equal(ReminderScheduler.ThresholdReachedReason, reasons[0]);
    }

    [Fact]
    public void Pause_DoesNotAccumulateElapsedWork_WhilePaused()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var activity = new FakeActivityStateProvider();
        var scheduler = new ReminderScheduler(
            workDuration: TimeSpan.FromMinutes(3),
            idlePauseThreshold: TimeSpan.FromSeconds(60),
            clock,
            activity);

        scheduler.Start();

        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();
        Assert.Equal(TimeSpan.FromMinutes(1), scheduler.ElapsedWork);

        scheduler.Pause();
        clock.Advance(TimeSpan.FromMinutes(10));
        scheduler.Tick();
        Assert.Equal(TimeSpan.FromMinutes(1), scheduler.ElapsedWork);

        scheduler.Resume();
        clock.Advance(TimeSpan.FromMinutes(2));
        scheduler.Tick();

        Assert.Equal(TimeSpan.FromMinutes(3), scheduler.ElapsedWork);
    }

    [Fact]
    public void Tick_DoesNotAccumulate_WhenIdleDurationExceedsThreshold()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var activity = new FakeActivityStateProvider();
        var scheduler = new ReminderScheduler(
            workDuration: TimeSpan.FromMinutes(2),
            idlePauseThreshold: TimeSpan.FromSeconds(60),
            clock,
            activity);

        scheduler.Start();

        activity.IdleDuration = TimeSpan.FromSeconds(10);
        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();
        Assert.Equal(TimeSpan.FromMinutes(1), scheduler.ElapsedWork);

        activity.IdleDuration = TimeSpan.FromMinutes(5);
        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();
        Assert.Equal(TimeSpan.FromMinutes(1), scheduler.ElapsedWork);

        activity.IdleDuration = TimeSpan.FromSeconds(10);
        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();
        Assert.Equal(TimeSpan.FromMinutes(2), scheduler.ElapsedWork);
    }

    [Fact]
    public void Pause_PreventsTrigger_UntilResume()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var activity = new FakeActivityStateProvider();
        var scheduler = new ReminderScheduler(
            workDuration: TimeSpan.FromMinutes(2),
            idlePauseThreshold: TimeSpan.FromSeconds(60),
            clock,
            activity);

        var reasons = new List<string>();
        scheduler.ReminderDue += (_, e) => reasons.Add(e.Reason);

        scheduler.Start();

        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        scheduler.Pause();
        clock.Advance(TimeSpan.FromMinutes(10));
        scheduler.Tick();
        Assert.Empty(reasons);

        scheduler.Resume();
        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        Assert.Single(reasons);
        Assert.Equal(ReminderScheduler.ThresholdReachedReason, reasons[0]);
    }

    [Fact]
    public void Tick_DefersWhenFullscreen_AndReplaysOnceAfterExitFullscreen()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var activity = new FakeActivityStateProvider();
        var guard = new FakeDoNotDisturbGuard { IsFullscreen = true };
        var store = new InMemoryReminderEventStore();
        var scheduler = new ReminderScheduler(
            workDuration: TimeSpan.FromMinutes(1),
            idlePauseThreshold: TimeSpan.FromSeconds(60),
            clock,
            activity,
            guard,
            store);

        var reasons = new List<string>();
        scheduler.ReminderDue += (_, e) => reasons.Add(e.Reason);

        scheduler.Start();

        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        Assert.Empty(reasons);
        Assert.Single(store.Records);
        Assert.Equal(ReminderScheduler.DeferredFullscreenReason, store.Records[0].Reason);
        Assert.Equal(ReminderScheduler.DeferredAction, store.Records[0].Action);

        clock.Advance(TimeSpan.FromMinutes(2));
        scheduler.Tick();
        Assert.Empty(reasons);
        Assert.Single(store.Records);

        guard.IsFullscreen = false;
        clock.Advance(TimeSpan.FromSeconds(1));
        scheduler.Tick();

        Assert.Single(reasons);
        Assert.Equal(ReminderScheduler.DeferredFullscreenReason, reasons[0]);
        Assert.Equal(2, store.Records.Count);
        Assert.Equal(ReminderScheduler.DeferredFullscreenReason, store.Records[1].Reason);
        Assert.Equal(ReminderScheduler.TriggeredAction, store.Records[1].Action);
    }

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateTimeOffset start)
        {
            UtcNow = start;
        }

        public DateTimeOffset UtcNow { get; private set; }

        public void Advance(TimeSpan delta)
        {
            UtcNow = UtcNow.Add(delta);
        }
    }

    private sealed class FakeActivityStateProvider : IActivityStateProvider
    {
        public TimeSpan IdleDuration { get; set; }

        public TimeSpan GetIdleDuration()
        {
            return IdleDuration;
        }
    }

    private sealed class FakeDoNotDisturbGuard : IDoNotDisturbGuard
    {
        public bool IsFullscreen { get; set; }

        public bool ShouldDeferReminder()
        {
            return IsFullscreen;
        }
    }
}