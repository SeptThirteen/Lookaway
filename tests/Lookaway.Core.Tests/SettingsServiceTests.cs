using Lookaway.Core;
using Lookaway.Infrastructure;

namespace Lookaway.Core.Tests;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _tempDirectory;
    private readonly string _settingsFilePath;
    private readonly SettingsService _service;

    public SettingsServiceTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), "Lookaway.Tests", Guid.NewGuid().ToString("N"));
        _settingsFilePath = Path.Combine(_tempDirectory, "settings.json");
        _service = new SettingsService(_settingsFilePath);
    }

    [Fact]
    public void Load_CreatesDefaultFile_WhenMissing()
    {
        var settings = _service.Load();

        Assert.True(File.Exists(_settingsFilePath));
        Assert.Equal(45, settings.WorkMinutes);
        Assert.Equal(20, settings.BreakSeconds);
        Assert.Equal(5, settings.SnoozeMinutes);
        Assert.Equal(60, settings.IdlePauseSeconds);
        Assert.False(settings.LaunchOnStartup);
    }

    [Fact]
    public void Save_ThenLoad_PersistsValues()
    {
        var expected = new LookawaySettings
        {
            WorkMinutes = 50,
            BreakSeconds = 25,
            SnoozeMinutes = 8,
            IdlePauseSeconds = 90,
            LaunchOnStartup = true
        };

        _service.Save(expected);

        var reloadedService = new SettingsService(_settingsFilePath);
        var actual = reloadedService.Load();

        Assert.Equal(expected.WorkMinutes, actual.WorkMinutes);
        Assert.Equal(expected.BreakSeconds, actual.BreakSeconds);
        Assert.Equal(expected.SnoozeMinutes, actual.SnoozeMinutes);
        Assert.Equal(expected.IdlePauseSeconds, actual.IdlePauseSeconds);
        Assert.Equal(expected.LaunchOnStartup, actual.LaunchOnStartup);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }
}