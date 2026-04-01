using Lookaway.Core;

namespace Lookaway.Core.Tests;

public class PlaceholderTests
{
    [Fact]
    public void CoreAssemblyMarker_TypeExists()
    {
        Assert.NotNull(typeof(CoreAssemblyMarker));
    }
}