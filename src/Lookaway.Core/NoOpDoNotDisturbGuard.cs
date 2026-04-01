namespace Lookaway.Core;

public sealed class NoOpDoNotDisturbGuard : IDoNotDisturbGuard
{
    public bool ShouldDeferReminder()
    {
        return false;
    }
}