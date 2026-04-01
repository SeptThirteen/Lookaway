using Lookaway.Core;
using System.Runtime.InteropServices;

namespace Lookaway.App.Services;

public sealed class SystemActivityStateProvider : IActivityStateProvider
{
    public TimeSpan GetIdleDuration()
    {
        var info = new LastInputInfo
        {
            CbSize = (uint)Marshal.SizeOf<LastInputInfo>()
        };

        if (!GetLastInputInfo(ref info))
        {
            return TimeSpan.Zero;
        }

        var idleMilliseconds = Environment.TickCount64 - info.DwTime;
        if (idleMilliseconds < 0)
        {
            return TimeSpan.Zero;
        }

        return TimeSpan.FromMilliseconds(idleMilliseconds);
    }

    [DllImport("user32.dll")]
    private static extern bool GetLastInputInfo(ref LastInputInfo plii);

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint CbSize;
        public uint DwTime;
    }
}