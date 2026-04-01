using System.Drawing;
using System.Windows.Forms;

namespace Lookaway.App.Tray;

public sealed class TrayService : IDisposable
{
    private readonly Services.AppErrorLogger _errorLogger;

    public TrayService(Services.AppErrorLogger errorLogger)
    {
        _errorLogger = errorLogger;
    }

    private NotifyIcon? _notifyIcon;
    private ContextMenuStrip? _contextMenu;
    private ToolStripMenuItem? _statusItem;
    private ToolStripMenuItem? _pauseItem;
    private ToolStripMenuItem? _resumeItem;

    public void Initialize(
        Action showMainWindow,
        Action pauseReminders,
        Action resumeReminders,
        Action exitApplication)
    {
        try
        {
            _contextMenu = new ContextMenuStrip();
            _statusItem = new ToolStripMenuItem("状态：提醒运行中") { Enabled = false };

            var showItem = new ToolStripMenuItem("显示主窗口");
            showItem.Click += (_, _) => RunOnUiThread(showMainWindow);

            _pauseItem = new ToolStripMenuItem("暂停提醒");
            _pauseItem.Click += (_, _) => RunOnUiThread(pauseReminders);

            _resumeItem = new ToolStripMenuItem("恢复提醒") { Enabled = false };
            _resumeItem.Click += (_, _) => RunOnUiThread(resumeReminders);

            var exitItem = new ToolStripMenuItem("退出应用");
            exitItem.Click += (_, _) => RunOnUiThread(exitApplication);

            _contextMenu.Items.Add(_statusItem);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(showItem);
            _contextMenu.Items.Add(_pauseItem);
            _contextMenu.Items.Add(_resumeItem);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(exitItem);

            _notifyIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = BuildNotifyText(isPaused: false),
                Visible = true,
                ContextMenuStrip = _contextMenu
            };

            _notifyIcon.DoubleClick += (_, _) => RunOnUiThread(showMainWindow);
        }
        catch (Exception ex)
        {
            _errorLogger.Log("tray.initialize", ex);
        }
    }

    public void UpdateStatus(bool isPaused)
    {
        if (_notifyIcon is null || _statusItem is null || _pauseItem is null || _resumeItem is null)
        {
            return;
        }

        _notifyIcon.Text = BuildNotifyText(isPaused);
        _statusItem.Text = isPaused ? "状态：提醒已暂停" : "状态：提醒运行中";
        _pauseItem.Enabled = !isPaused;
        _resumeItem.Enabled = isPaused;
    }

    public void Dispose()
    {
        if (_notifyIcon is not null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _notifyIcon = null;
        }

        _contextMenu?.Dispose();
        _contextMenu = null;
        _statusItem = null;
        _pauseItem = null;
        _resumeItem = null;
    }

    private static string BuildNotifyText(bool isPaused)
    {
        var text = isPaused ? "Lookaway - 提醒已暂停" : "Lookaway - 提醒运行中";
        return text.Length <= 63 ? text : text[..63];
    }

    private static void RunOnUiThread(Action action)
    {
        if (System.Windows.Application.Current.Dispatcher.CheckAccess())
        {
            action();
            return;
        }

        System.Windows.Application.Current.Dispatcher.Invoke(action);
    }
}