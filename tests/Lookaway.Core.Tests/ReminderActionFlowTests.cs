using Lookaway.Core;

namespace Lookaway.Core.Tests;

public sealed class ReminderActionFlowTests
{
    [Fact]
    public void CompleteBreak_LogsCompletedAction_AndResetsCycle()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var activity = new FakeActivityStateProvider();
        var store = new InMemoryReminderEventStore();
        var scheduler = new ReminderScheduler(
            workDuration: TimeSpan.FromMinutes(1),
            idlePauseThreshold: TimeSpan.FromSeconds(60),
            clock,
            activity,
            eventStore: store);

        scheduler.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        var handled = scheduler.CompleteBreak();

        Assert.True(handled);
        Assert.False(scheduler.HasPendingReminder);
        Assert.Equal(TimeSpan.Zero, scheduler.ElapsedWork);

        Assert.Equal(2, store.Records.Count);
        Assert.Equal(ReminderScheduler.ThresholdReachedReason, store.Records[0].Reason);
        Assert.Equal(ReminderScheduler.TriggeredAction, store.Records[0].Action);
        Assert.Equal(ReminderScheduler.ThresholdReachedReason, store.Records[1].Reason);
        Assert.Equal("completed", store.Records[1].Action);
        Assert.All(store.Records, record =>
        {
            Assert.NotEqual(default, record.OccurredAt);
            Assert.False(string.IsNullOrWhiteSpace(record.Reason));
            Assert.False(string.IsNullOrWhiteSpace(record.Action));
        });
    }

    [Fact]
    public void Skip_LogsSkippedAction_AndResetsCycle()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var activity = new FakeActivityStateProvider();
        var store = new InMemoryReminderEventStore();
        var scheduler = new ReminderScheduler(
            workDuration: TimeSpan.FromMinutes(1),
            idlePauseThreshold: TimeSpan.FromSeconds(60),
            clock,
            activity,
            eventStore: store);

        scheduler.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        var handled = scheduler.Skip();

        Assert.True(handled);
        Assert.False(scheduler.HasPendingReminder);
        Assert.Equal(TimeSpan.Zero, scheduler.ElapsedWork);

        Assert.Equal(2, store.Records.Count);
        Assert.Equal(ReminderScheduler.ThresholdReachedReason, store.Records[1].Reason);
        Assert.Equal("skipped", store.Records[1].Action);
    }

    [Fact]
    public void Snooze_ReplaysReminder_AfterConfiguredDuration_AndLogsAction()
    {
        var clock = new FakeClock(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero));
        var activity = new FakeActivityStateProvider();
        var store = new InMemoryReminderEventStore();
        var scheduler = new ReminderScheduler(
            workDuration: TimeSpan.FromMinutes(1),
            idlePauseThreshold: TimeSpan.FromSeconds(60),
            clock,
            activity,
            eventStore: store);

        var reasons = new List<string>();
        scheduler.ReminderDue += (_, e) => reasons.Add(e.Reason);

        scheduler.Start();

        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        var snoozed = scheduler.Snooze(TimeSpan.FromMinutes(5));
        Assert.True(snoozed);
        Assert.False(scheduler.HasPendingReminder);

        clock.Advance(TimeSpan.FromMinutes(4));
        scheduler.Tick();
        Assert.Single(reasons);

        clock.Advance(TimeSpan.FromMinutes(1));
        scheduler.Tick();

        Assert.Equal(2, reasons.Count);
        Assert.Equal(ReminderScheduler.ThresholdReachedReason, reasons[0]);
        Assert.Equal(ReminderScheduler.SnoozedReplayReason, reasons[1]);

        Assert.Equal(3, store.Records.Count);
        Assert.Equal(ReminderScheduler.ThresholdReachedReason, store.Records[0].Reason);
        Assert.Equal(ReminderScheduler.TriggeredAction, store.Records[0].Action);
        Assert.Equal("snoozed", store.Records[1].Action);
        Assert.Equal(ReminderScheduler.SnoozedReplayReason, store.Records[2].Reason);
        Assert.Equal(ReminderScheduler.TriggeredAction, store.Records[2].Action);
        Assert.Equal(TimeSpan.FromMinutes(5), store.Records[2].OccurredAt - store.Records[1].OccurredAt);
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
}