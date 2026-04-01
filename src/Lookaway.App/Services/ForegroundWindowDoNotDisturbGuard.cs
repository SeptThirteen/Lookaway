using System.Runtime.InteropServices;
using Lookaway.Core;

namespace Lookaway.App.Services;

public sealed class ForegroundWindowDoNotDisturbGuard : IDoNotDisturbGuard
{
    public bool ShouldDeferReminder()
    {
        var handle = GetForegroundWindow();
        if (handle == IntPtr.Zero)
        {
            return false;
        }

        if (!GetWindowRect(handle, out var windowRect))
        {
            return false;
        }

        var monitor = MonitorFromWindow(handle, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero)
        {
            return false;
        }

        var monitorInfo = new MonitorInfo
        {
            Size = Marshal.SizeOf<MonitorInfo>()
        };

        if (!GetMonitorInfo(monitor, ref monitorInfo))
        {
            return false;
        }

        return windowRect.Left <= monitorInfo.Monitor.Left
            && windowRect.Top <= monitorInfo.Monitor.Top
            && windowRect.Right >= monitorInfo.Monitor.Right
            && windowRect.Bottom >= monitorInfo.Monitor.Bottom;
    }

    private const uint MonitorDefaultToNearest = 2;

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect lpRect);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
    }
}