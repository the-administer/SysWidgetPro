using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SysWidgets.Core;

/// <summary>
/// Win32 interop used for the frosted-glass (acrylic) blur-behind effect,
/// rounded Win11 corners, click-through windows and lightweight CPU/RAM sampling.
/// All calls are best-effort: failures are swallowed so the app degrades to a
/// plain translucent background instead of crashing on older Windows builds.
/// </summary>
internal static class NativeMethods
{
    #region Global hotkey

    public const int WM_HOTKEY = 0x0312;
    public const int MOD_CONTROL = 0x0002;
    public const int MOD_SHIFT = 0x0004;

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    #endregion

    #region Acrylic / blur-behind

    private enum AccentState
    {
        ACCENT_DISABLED = 0,
        ACCENT_ENABLE_GRADIENT = 1,
        ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
        ACCENT_ENABLE_BLURBEHIND = 3,
        ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
        ACCENT_INVALID_STATE = 5
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public AccentState AccentState;
        public uint AccentFlags;
        public uint GradientColor;
        public uint AnimationId;
    }

    private enum WindowCompositionAttribute
    {
        WCA_ACCENT_POLICY = 19
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public WindowCompositionAttribute Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int sizeOfValue);

    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    /// <summary>Enables acrylic blur-behind tinted with <paramref name="tint"/> on the given window.</summary>
    public static void EnableAcrylic(Window window, Color tint, byte tintOpacity = 140)
    {
        try
        {
            var helper = new WindowInteropHelper(window);
            var hwnd = helper.Handle;
            if (hwnd == IntPtr.Zero) return;

            // DWM sometimes caches the blur composition and won't repaint just from a
            // tint-color change while the accent stays continuously enabled, so briefly
            // clear it first to force a fresh recomposite with the new colour.
            ApplyAccentPolicy(hwnd, new AccentPolicy { AccentState = AccentState.ACCENT_DISABLED });

            uint abgr = (uint)tintOpacity << 24 | (uint)tint.B << 16 | (uint)tint.G << 8 | tint.R;

            var accent = new AccentPolicy
            {
                AccentState = AccentState.ACCENT_ENABLE_ACRYLICBLURBEHIND,
                GradientColor = abgr,
                AccentFlags = 2 // draw border via DWM
            };

            ApplyAccentPolicy(hwnd, accent);

            int round = DWMWCP_ROUND;
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));

            int dark = 1;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
        }
        catch
        {
            // Older Windows builds / restricted environments: ignore, plain translucent brush remains.
        }
    }

    private static void ApplyAccentPolicy(IntPtr hwnd, AccentPolicy accent)
    {
        int size = Marshal.SizeOf(accent);
        IntPtr accentPtr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(accent, accentPtr, false);

            var data = new WindowCompositionAttributeData
            {
                Attribute = WindowCompositionAttribute.WCA_ACCENT_POLICY,
                SizeOfData = size,
                Data = accentPtr
            };

            SetWindowCompositionAttribute(hwnd, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(accentPtr);
        }
    }

    /// <summary>Turns off the native acrylic blur-behind previously enabled via <see cref="EnableAcrylic"/>.</summary>
    public static void DisableAcrylic(Window window)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            ApplyAccentPolicy(hwnd, new AccentPolicy { AccentState = AccentState.ACCENT_DISABLED });
        }
        catch
        {
            // ignore
        }
    }

    #endregion

    #region Click-through

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_LAYERED = 0x00080000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new IntPtr(GetWindowLong32(hWnd, nIndex));

    private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong) =>
        IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));

    /// <summary>Toggles whether mouse clicks pass through the window to whatever is behind it.</summary>
    public static void SetClickThrough(Window window, bool enabled)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            var current = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            long style = enabled
                ? current | WS_EX_TRANSPARENT | WS_EX_LAYERED
                : current & ~WS_EX_TRANSPARENT;

            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
        }
        catch
        {
            // ignore
        }
    }

    #endregion

    #region CPU / Memory sampling

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint dwLowDateTime;
        public uint dwHighDateTime;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FILETIME idleTime, out FILETIME kernelTime, out FILETIME userTime);

    private static ulong ToUlong(FILETIME ft) => ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime;

    /// <summary>Returns (idle, kernel, user) 100ns tick counts since boot, for CPU delta sampling.</summary>
    public static (ulong idle, ulong kernel, ulong user) GetSystemTimeSnapshot()
    {
        if (GetSystemTimes(out var idle, out var kernel, out var user))
        {
            return (ToUlong(idle), ToUlong(kernel), ToUlong(user));
        }
        return (0, 0, 0);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    public static (double usedPercent, ulong totalBytes, ulong availableBytes) GetMemoryStatus()
    {
        var status = new MEMORYSTATUSEX { dwLength = 0 };
        status.dwLength = (uint)Marshal.SizeOf(status);
        if (GlobalMemoryStatusEx(ref status))
        {
            return (status.dwMemoryLoad, status.ullTotalPhys, status.ullAvailPhys);
        }
        return (0, 0, 0);
    }

    #endregion
}
