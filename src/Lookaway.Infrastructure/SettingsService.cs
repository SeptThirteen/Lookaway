using System.Text.Json;
using Lookaway.Core;

namespace Lookaway.Infrastructure;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _settingsFilePath;

    public SettingsService(string settingsFilePath)
    {
        if (string.IsNullOrWhiteSpace(settingsFilePath))
        {
            throw new ArgumentException("Settings file path is required.", nameof(settingsFilePath));
        }

        _settingsFilePath = settingsFilePath;
    }

    public LookawaySettings Load()
    {
        if (!File.Exists(_settingsFilePath))
        {
            var defaults = new LookawaySettings();
            Save(defaults);
            return defaults;
        }

        try
        {
            var json = File.ReadAllText(_settingsFilePath);
            var loaded = JsonSerializer.Deserialize<LookawaySettings>(json);
            if (loaded is not null)
            {
                return loaded;
            }
        }
        catch (JsonException)
        {
            // Fall back to defaults when file content is invalid.
        }

        var fallback = new LookawaySettings();
        Save(fallback);
        return fallback;
    }

    public void Save(LookawaySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var directory = Path.GetDirectoryName(_settingsFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(_settingsFilePath, json);
    }
}