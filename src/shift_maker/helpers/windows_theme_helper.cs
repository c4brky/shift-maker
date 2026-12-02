// made by c4brky
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ShiftMaker.Helpers;

public static class WindowsThemeHelper
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;
    private const uint MONITOR_DEFAULTTONEAREST = 2;
    private const int MDT_EFFECTIVE_DPI = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    public static void ApplyModernWindowChromeIfSupported(Window window, bool isDarkTheme = true)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            if (Environment.OSVersion.Version.Build >= 19041)
            {
                int darkMode = isDarkTheme ? 1 : 0;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));
            }

            if (Environment.OSVersion.Version.Build >= 22000)
            {
                int preference = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
            }
        }
        catch
        {
            // Safe no-op on older Windows builds
        }
    }

    /// <summary>
    /// Sizes the window to fillRatio (default 75%) of the active monitor's working area
    /// (supports landscape, portrait/rotated, multi-monitor and per-monitor DPI) and centers it.
    /// </summary>
    public static void ApplyResponsiveStartupBounds(Window window, double fillRatio = 0.75)
    {
        try
        {
            fillRatio = Math.Clamp(fillRatio, 0.4, 0.95);

            double workLeft;
            double workTop;
            double workWidth;
            double workHeight;

            var hwnd = new WindowInteropHelper(window).Handle;
            IntPtr hMonitor = hwnd != IntPtr.Zero
                ? MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST)
                : (GetCursorPos(out var pt) ? MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST) : IntPtr.Zero);

            var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (hMonitor != IntPtr.Zero && GetMonitorInfo(hMonitor, ref mi))
            {
                double scaleX = 1.0;
                double scaleY = 1.0;
                try
                {
                    if (GetDpiForMonitor(hMonitor, MDT_EFFECTIVE_DPI, out uint dpiX, out uint dpiY) == 0 && dpiX > 0 && dpiY > 0)
                    {
                        scaleX = dpiX / 96.0;
                        scaleY = dpiY / 96.0;
                    }
                }
                catch
                {
                    // Fallback to 96 DPI (1.0)
                }

                workLeft = mi.rcWork.Left / scaleX;
                workTop = mi.rcWork.Top / scaleY;
                workWidth = (mi.rcWork.Right - mi.rcWork.Left) / scaleX;
                workHeight = (mi.rcWork.Bottom - mi.rcWork.Top) / scaleY;
            }
            else
            {
                var wa = SystemParameters.WorkArea;
                workLeft = wa.Left;
                workTop = wa.Top;
                workWidth = wa.Width;
                workHeight = wa.Height;
            }

            if (workWidth <= 0 || workHeight <= 0) return;

            double targetWidth = Math.Round(workWidth * fillRatio);
            double targetHeight = Math.Round(workHeight * fillRatio);

            window.MinWidth = Math.Min(720, targetWidth);
            window.MinHeight = Math.Min(500, targetHeight);
            window.Width = targetWidth;
            window.Height = targetHeight;
            window.Left = Math.Round(workLeft + (workWidth - targetWidth) / 2.0);
            window.Top = Math.Round(workTop + (workHeight - targetHeight) / 2.0);
        }
        catch
        {
            // Fallback to XAML defaults if monitor query fails
        }
    }
}
