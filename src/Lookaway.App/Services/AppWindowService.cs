using System.Windows;

namespace Lookaway.App.Services;

public sealed class AppWindowService
{
    public void ShowMainWindow()
    {
        if (System.Windows.Application.Current.MainWindow is not Window mainWindow)
        {
            return;
        }

        if (!mainWindow.IsVisible)
        {
            mainWindow.Show();
        }

        mainWindow.ShowInTaskbar = true;
        if (mainWindow.WindowState == WindowState.Minimized)
        {
            mainWindow.WindowState = WindowState.Normal;
        }

        mainWindow.Activate();
    }

    public void HideMainWindowToTray()
    {
        if (System.Windows.Application.Current.MainWindow is not Window mainWindow)
        {
            return;
        }

        mainWindow.ShowInTaskbar = false;
        mainWindow.Hide();
    }

    public void Shutdown()
    {
        System.Windows.Application.Current.Shutdown();
    }
}