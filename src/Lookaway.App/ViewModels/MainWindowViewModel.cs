using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Lookaway.App.Commands;
using Lookaway.App.Services;
using Lookaway.Core;
using Lookaway.Infrastructure;

namespace Lookaway.App.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly ReminderRuntimeService _runtimeService;
    private readonly AppWindowService _windowService;
    private readonly SettingsService _settingsService;
    private readonly LookawaySettings _settings;
    private readonly StartupManager _startupManager;
    private readonly ReminderEventCsvExporter _csvExporter;
    private readonly string _eventLogPath;
    private readonly string _csvExportPath;
    private readonly AppErrorLogger _errorLogger;
    private readonly RelayCommand _pauseRemindersCommand;
    private readonly RelayCommand _resumeRemindersCommand;
    private readonly RelayCommand _applyWorkMinutesCommand;
    private readonly RelayCommand _applyLaunchOnStartupCommand;

    private bool _exitRequested;
    private bool _launchOnStartupEnabled;
    private string _workMinutesInput;

    public MainWindowViewModel(
        ReminderRuntimeService runtimeService,
        AppWindowService windowService,
        SettingsService settingsService,
        LookawaySettings settings,
        StartupManager startupManager,
        ReminderEventCsvExporter csvExporter,
        string eventLogPath,
        string csvExportPath,
        AppErrorLogger errorLogger)
    {
        _runtimeService = runtimeService ?? throw new ArgumentNullException(nameof(runtimeService));
        _windowService = windowService ?? throw new ArgumentNullException(nameof(windowService));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _startupManager = startupManager ?? throw new ArgumentNullException(nameof(startupManager));
        _csvExporter = csvExporter ?? throw new ArgumentNullException(nameof(csvExporter));
        _eventLogPath = eventLogPath ?? throw new ArgumentNullException(nameof(eventLogPath));
        _csvExportPath = csvExportPath ?? throw new ArgumentNullException(nameof(csvExportPath));
        _errorLogger = errorLogger ?? throw new ArgumentNullException(nameof(errorLogger));

        _pauseRemindersCommand = new RelayCommand(
            execute: () => _runtimeService.Pause(),
            canExecute: () => !_runtimeService.IsPaused);

        _resumeRemindersCommand = new RelayCommand(
            execute: () => _runtimeService.Resume(),
            canExecute: () => _runtimeService.IsPaused);

        _applyWorkMinutesCommand = new RelayCommand(
            execute: ApplyWorkMinutes,
            canExecute: CanApplyWorkMinutes);

        _applyLaunchOnStartupCommand = new RelayCommand(
            execute: ApplyLaunchOnStartup,
            canExecute: CanApplyLaunchOnStartup);

        ShowMainWindowCommand = new RelayCommand(() => _windowService.ShowMainWindow());
        HideToTrayCommand = new RelayCommand(() => _windowService.HideMainWindowToTray());
        ApplyWorkMinutesCommand = _applyWorkMinutesCommand;
        ApplyLaunchOnStartupCommand = _applyLaunchOnStartupCommand;
        ExportLogsCsvCommand = new RelayCommand(ExportLogsCsv);
        ExitApplicationCommand = new RelayCommand(ExitApplication);

        _workMinutesInput = _runtimeService.WorkMinutes.ToString(CultureInfo.InvariantCulture);
        _launchOnStartupEnabled = _settings.LaunchOnStartup;

        _runtimeService.StatusChanged += OnRuntimeStatusChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ICommand PauseRemindersCommand => _pauseRemindersCommand;

    public ICommand ResumeRemindersCommand => _resumeRemindersCommand;

    public ICommand ShowMainWindowCommand { get; }

    public ICommand HideToTrayCommand { get; }

    public ICommand ApplyWorkMinutesCommand { get; }

    public ICommand ApplyLaunchOnStartupCommand { get; }

    public ICommand ExportLogsCsvCommand { get; }

    public ICommand ExitApplicationCommand { get; }

    public string StatusText => _runtimeService.StatusText;

    public string ElapsedWorkText => FormatDuration(_runtimeService.ElapsedWork);

    public string WorkMinutesInput
    {
        get => _workMinutesInput;
        set
        {
            if (_workMinutesInput == value)
            {
                return;
            }

            _workMinutesInput = value;
            OnPropertyChanged();
            _applyWorkMinutesCommand.RaiseCanExecuteChanged();
        }
    }

    public string ExportPathText => _csvExportPath;

    public bool LaunchOnStartupEnabled
    {
        get => _launchOnStartupEnabled;
        set
        {
            if (_launchOnStartupEnabled == value)
            {
                return;
            }

            _launchOnStartupEnabled = value;
            OnPropertyChanged();
            _applyLaunchOnStartupCommand.RaiseCanExecuteChanged();
        }
    }

    public void HandleWindowClosing(CancelEventArgs e)
    {
        if (_exitRequested)
        {
            return;
        }

        e.Cancel = true;
        _windowService.HideMainWindowToTray();
    }

    private void ExitApplication()
    {
        _exitRequested = true;
        _windowService.Shutdown();
    }

    private void OnRuntimeStatusChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(ElapsedWorkText));
        _pauseRemindersCommand.RaiseCanExecuteChanged();
        _resumeRemindersCommand.RaiseCanExecuteChanged();
        _applyWorkMinutesCommand.RaiseCanExecuteChanged();
    }

    private static string FormatDuration(TimeSpan value)
    {
        return $"{(int)value.TotalHours:00}:{value.Minutes:00}:{value.Seconds:00}";
    }

    private bool CanApplyWorkMinutes()
    {
        return TryParseWorkMinutes(out _);
    }

    private bool CanApplyLaunchOnStartup()
    {
        return LaunchOnStartupEnabled != _settings.LaunchOnStartup;
    }

    private void ApplyWorkMinutes()
    {
        if (!TryParseWorkMinutes(out var minutes))
        {
            return;
        }

        try
        {
            _runtimeService.UpdateWorkMinutes(minutes);
            _settings.WorkMinutes = minutes;
            _settingsService.Save(_settings);
            WorkMinutesInput = minutes.ToString(CultureInfo.InvariantCulture);
        }
        catch (Exception ex)
        {
            _errorLogger.Log("settings.work_minutes", ex);
        }
    }

    private bool TryParseWorkMinutes(out int minutes)
    {
        if (!int.TryParse(WorkMinutesInput, NumberStyles.None, CultureInfo.InvariantCulture, out minutes))
        {
            return false;
        }

        return minutes is >= 1 and <= 300;
    }

    private void ExportLogsCsv()
    {
        try
        {
            _csvExporter.Export(_eventLogPath, _csvExportPath);
            OnPropertyChanged(nameof(ExportPathText));
        }
        catch (Exception ex)
        {
            _errorLogger.Log("logs.export_csv", ex);
        }
    }

    private void ApplyLaunchOnStartup()
    {
        try
        {
            _startupManager.SetEnabled(LaunchOnStartupEnabled);
            _settings.LaunchOnStartup = LaunchOnStartupEnabled;
            _settingsService.Save(_settings);
            _applyLaunchOnStartupCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            _errorLogger.Log("settings.launch_on_startup", ex);
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}