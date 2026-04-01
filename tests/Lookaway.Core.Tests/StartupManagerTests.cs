using Lookaway.Infrastructure;

namespace Lookaway.Core.Tests;

public sealed class StartupManagerTests
{
    [Fact]
    public void SetEnabled_True_WritesExpectedCommand()
    {
        var store = new FakeStartupRegistryStore();
        var manager = new StartupManager("Lookaway", @"C:\Apps\Lookaway.App.exe", store);

        manager.SetEnabled(true);

        Assert.True(manager.IsEnabled());
        Assert.Equal("\"C:\\Apps\\Lookaway.App.exe\"", store.GetValue("Lookaway"));
    }

    [Fact]
    public void SetEnabled_False_RemovesRegistryValue()
    {
        var store = new FakeStartupRegistryStore();
        var manager = new StartupManager("Lookaway", @"C:\Apps\Lookaway.App.exe", store);
        manager.SetEnabled(true);

        manager.SetEnabled(false);

        Assert.False(manager.IsEnabled());
        Assert.Null(store.GetValue("Lookaway"));
    }

    private sealed class FakeStartupRegistryStore : IStartupRegistryStore
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

        public string? GetValue(string name)
        {
            return _values.TryGetValue(name, out var value) ? value : null;
        }

        public void SetValue(string name, string value)
        {
            _values[name] = value;
        }

        public void DeleteValue(string name)
        {
            _values.Remove(name);
        }
    }
}