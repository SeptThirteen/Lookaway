using System.IO;
using System.Windows;
using Lookaway.App.Services;
using Lookaway.App.Tray;
using Lookaway.App.ViewModels;
using Lookaway.Core;
using Lookaway.Infrastructure;
using WpfApplication = System.Windows.Application;

namespace Lookaway.App;

public partial class App : WpfApplication
{
	private ReminderRuntimeService? _runtimeService;
	private TrayService? _trayService;
	private AppErrorLogger? _errorLogger;

	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		_errorLogger = new AppErrorLogger(BuildErrorsLogPath());

		var settingsService = new SettingsService(BuildSettingsPath());
		var settings = settingsService.Load();
		var startupManager = new StartupManager("Lookaway", BuildStartupExecutablePath());
		startupManager.SetEnabled(settings.LaunchOnStartup);
		var eventLogPath = BuildReminderEventsLogPath();
		var csvExportPath = BuildReminderEventsCsvPath();
		var eventStore = new FileReminderEventStore(eventLogPath, new InMemoryReminderEventStore());
		var doNotDisturbGuard = new ForegroundWindowDoNotDisturbGuard();

		var scheduler = new ReminderScheduler(
			workDuration: TimeSpan.FromMinutes(settings.WorkMinutes),
			idlePauseThreshold: TimeSpan.FromSeconds(settings.IdlePauseSeconds),
			clock: new SystemClock(),
			activityStateProvider: new SystemActivityStateProvider(),
			doNotDisturbGuard: doNotDisturbGuard,
			eventStore: eventStore);

		_runtimeService = new ReminderRuntimeService(
			scheduler,
			_errorLogger,
			TimeSpan.FromMinutes(settings.SnoozeMinutes));
		_runtimeService.Start();

		var windowService = new AppWindowService();
		var viewModel = new MainWindowViewModel(
			_runtimeService,
			windowService,
			settingsService,
			settings,
			startupManager,
			new ReminderEventCsvExporter(),
			eventLogPath,
			csvExportPath,
			_errorLogger);

		_trayService = new TrayService(_errorLogger);
		_trayService.Initialize(
			showMainWindow: () => viewModel.ShowMainWindowCommand.Execute(null),
			pauseReminders: () => viewModel.PauseRemindersCommand.Execute(null),
			resumeReminders: () => viewModel.ResumeRemindersCommand.Execute(null),
			exitApplication: () => viewModel.ExitApplicationCommand.Execute(null));
		_trayService.UpdateStatus(_runtimeService.IsPaused);

		_runtimeService.StatusChanged += OnRuntimeStatusChanged;
		_runtimeService.ReminderDue += OnReminderDue;

		var mainWindow = new MainWindow
		{
			DataContext = viewModel
		};

		MainWindow = mainWindow;
		mainWindow.Show();
	}

	protected override void OnExit(ExitEventArgs e)
	{
		if (_runtimeService is not null)
		{
			_runtimeService.StatusChanged -= OnRuntimeStatusChanged;
			_runtimeService.ReminderDue -= OnReminderDue;
			_runtimeService.Dispose();
		}

		_trayService?.Dispose();
		base.OnExit(e);
	}

	private void OnRuntimeStatusChanged(object? sender, EventArgs e)
	{
		_trayService?.UpdateStatus(_runtimeService?.IsPaused ?? false);
	}

	private void OnReminderDue(object? sender, ReminderDueEventArgs e)
	{
		if (_runtimeService is null)
		{
			return;
		}

		try
		{
			var message =
				$"已累计工作 {e.ElapsedWork:hh\\:mm\\:ss}，请开始远眺。\n\n"
				+ "选择‘是’=完成远眺，‘否’=延后提醒，‘取消’=跳过本次。";

			var result = System.Windows.MessageBox.Show(
				message,
				"Lookaway 提醒",
				MessageBoxButton.YesNoCancel,
				MessageBoxImage.Information,
				MessageBoxResult.Yes);

			switch (result)
			{
				case MessageBoxResult.Yes:
					_runtimeService.CompleteCurrentReminder();
					break;
				case MessageBoxResult.No:
					_runtimeService.SnoozeCurrentReminder();
					break;
				default:
					_runtimeService.SkipCurrentReminder();
					break;
			}
		}
		catch (Exception ex)
		{
			_errorLogger?.Log("reminder.popup", ex);
		}
	}

	private static string BuildSettingsPath()
	{
		var folder = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"Lookaway");
		return Path.Combine(folder, "settings.json");
	}

	private static string BuildReminderEventsLogPath()
	{
		var folder = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"Lookaway");
		return Path.Combine(folder, "reminder-events.jsonl");
	}

	private static string BuildReminderEventsCsvPath()
	{
		var folder = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"Lookaway");
		return Path.Combine(folder, "reminder-events-export.csv");
	}

	private static string BuildErrorsLogPath()
	{
		var folder = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
			"Lookaway");
		return Path.Combine(folder, "errors.log");
	}

	private static string BuildStartupExecutablePath()
	{
		return Environment.ProcessPath
			?? Path.Combine(AppContext.BaseDirectory, "Lookaway.App.exe");
	}
}