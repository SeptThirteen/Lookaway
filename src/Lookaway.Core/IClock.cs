namespace Lookaway.Core;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}