namespace Lookaway.Core;

public sealed class LookawaySettings
{
    public int WorkMinutes { get; set; } = 45;

    public int BreakSeconds { get; set; } = 20;

    public int SnoozeMinutes { get; set; } = 5;

    public int IdlePauseSeconds { get; set; } = 60;

    public bool LaunchOnStartup { get; set; } = false;
}