namespace Lookaway.Core;

public interface IActivityStateProvider
{
    TimeSpan GetIdleDuration();
}