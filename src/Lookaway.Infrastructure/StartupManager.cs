using Microsoft.Win32;
using System.Runtime.Versioning;

namespace Lookaway.Infrastructure;

public interface IStartupRegistryStore
{
    string? GetValue(string name);

    void SetValue(string name, string value);

    void DeleteValue(string name);
}

public sealed class StartupManager
{
    private readonly string _appName;
    private readonly string _command;
    private readonly IStartupRegistryStore _registryStore;

    public StartupManager(string appName, string executablePath, IStartupRegistryStore? registryStore = null)
    {
        if (string.IsNullOrWhiteSpace(appName))
        {
            throw new ArgumentException("App name is required.", nameof(appName));
        }

        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new ArgumentException("Executable path is required.", nameof(executablePath));
        }

        _appName = appName;
        _command = Quote(executablePath);
        _registryStore = registryStore ?? new WindowsStartupRegistryStore();
    }

    public bool IsEnabled()
    {
        var value = _registryStore.GetValue(_appName);
        return string.Equals(value, _command, StringComparison.OrdinalIgnoreCase);
    }

    public void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            _registryStore.SetValue(_appName, _command);
            return;
        }

        _registryStore.DeleteValue(_appName);
    }

    private static string Quote(string path)
    {
        return path.StartsWith('"') ? path : $"\"{path}\"";
    }
}

public sealed class WindowsStartupRegistryStore : IStartupRegistryStore
{
    private const string RunKeyPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

    [SupportedOSPlatform("windows")]
    public string? GetValue(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(name) as string;
    }

    [SupportedOSPlatform("windows")]
    public void SetValue(string name, string value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("Unable to open startup registry key.");

        key.SetValue(name, value, RegistryValueKind.String);
    }

    [SupportedOSPlatform("windows")]
    public void DeleteValue(string name)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("Unable to open startup registry key.");

        key.DeleteValue(name, throwOnMissingValue: false);
    }
}