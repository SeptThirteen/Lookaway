namespace Lookaway.Core;

public interface IDoNotDisturbGuard
{
    bool ShouldDeferReminder();
}