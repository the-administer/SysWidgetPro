using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using SysWidgets.Controls;
using SysWidgets.Core;
using Forms = System.Windows.Forms;

namespace SysWidgets;

/// <summary>
/// Application entry point: loads settings, applies the saved theme, creates the
/// three widget windows and hosts a system-tray icon used to show/hide widgets,
/// switch themes and exit. The app has no main window and lives entirely in the tray.
/// </summary>
public partial class App : Application, ISettingsHost
{
    private AppSettings _settings = new();
    private Forms.NotifyIcon? _trayIcon;
    private SettingsWindow? _settingsWindow;

    private WidgetShellWindow? _diskWindow;
    private WidgetShellWindow? _networkWindow;
    private WidgetShellWindow? _performanceWindow;

    private Forms.ToolStripMenuItem? _diskMenuItem;
    private Forms.ToolStripMenuItem? _networkMenuItem;
    private Forms.ToolStripMenuItem? _performanceMenuItem;
    private Forms.ToolStripMenuItem? _startupMenuItem;
    private readonly List<Forms.ToolStripMenuItem> _themeMenuItems = new();
    private readonly DispatcherTimer _saveDebounceTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };

    private const string RunRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "SysWidgets";

    private const int HotkeyId = 0xB17D;
    private HwndSource? _hotkeySource;
    private Dictionary<string, bool>? _preHotkeyVisibility;

    public AppSettings Settings => _settings;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _settings = SettingsService.Load();
        ThemeManager.Apply(_settings.Theme);

        _saveDebounceTimer.Tick += (_, _) => { _saveDebounceTimer.Stop(); SaveSettings(); };

        var workArea = SystemParameters.WorkArea;

        _diskWindow = CreateWidget(
            "disk", "Disk Space", "\uE8B7", new DiskWidgetContent(),
            _settings.Disk, workArea.Right - 300, workArea.Top + 24);

        _networkWindow = CreateWidget(
            "network", "Network", "\uE968", new NetworkWidgetContent(),
            _settings.Network, workArea.Right - 300, workArea.Top + 220);

        _performanceWindow = CreateWidget(
            "performance", "System", "\uE9D9", new PerformanceWidgetContent(),
            _settings.Performance, workArea.Right - 300, workArea.Top + 440);

        BuildTrayIcon();
        EnableWidgetBoardHotkey(_settings.WidgetBoardHotkeyEnabled);
    }

    private WidgetShellWindow CreateWidget(string key, string title, string glyph, object content, WidgetState state, double defaultLeft, double defaultTop)
    {
        var window = new WidgetShellWindow(key, title, glyph, content)
        {
            Left = double.IsNaN(state.Left) ? defaultLeft : state.Left,
            Top = double.IsNaN(state.Top) ? defaultTop : state.Top
        };

        window.RestoreState(state);
        window.SetRefreshInterval(TimeSpan.FromSeconds(Math.Max(1, state.RefreshSeconds)));
        window.SetBackgroundEnabled(_settings.ShowWidgetBackground);

        window.RequestHide += () =>
        {
            window.Hide();
            SyncTrayCheckState();
            SaveSettings();
        };
        window.RequestExit += ExitApplication;
        window.SettingsChanged += SaveSettings;
        window.SettingsChanged += SyncThemeMenuChecks;
        window.LocationChanged += (_, _) => RequestDebouncedSave();

        if (state.Visible) window.Show();

        return window;
    }

    private void BuildTrayIcon()
    {
        var menu = new Forms.ContextMenuStrip();

        _diskMenuItem = AddToggleItem(menu, "Disk Space", _settings.Disk.Visible, _diskWindow!);
        _networkMenuItem = AddToggleItem(menu, "Network Speed", _settings.Network.Visible, _networkWindow!);
        _performanceMenuItem = AddToggleItem(menu, "CPU && Memory", _settings.Performance.Visible, _performanceWindow!);

        menu.Items.Add(new Forms.ToolStripSeparator());

        var themeRoot = new Forms.ToolStripMenuItem("Theme");
        foreach (var theme in ThemeManager.Themes)
        {
            var item = new Forms.ToolStripMenuItem(theme.DisplayName)
            {
                CheckOnClick = false,
                Checked = theme.Name == ThemeManager.CurrentThemeName,
                Tag = theme.Name
            };
            item.Click += (_, _) =>
            {
                ThemeManager.Apply(theme.Name);
                _settings.Theme = theme.Name;
                SyncThemeMenuChecks();
                SaveSettings();
            };
            _themeMenuItems.Add(item);
            themeRoot.DropDownItems.Add(item);
        }
        menu.Items.Add(themeRoot);

        menu.Items.Add(new Forms.ToolStripSeparator());

        _startupMenuItem = new Forms.ToolStripMenuItem("Start with Windows")
        {
            CheckOnClick = true,
            Checked = _settings.StartWithWindows
        };
        _startupMenuItem.Click += (_, _) =>
        {
            _settings.StartWithWindows = _startupMenuItem.Checked;
            ApplyStartupRegistration(_settings.StartWithWindows);
            SaveSettings();
        };
        menu.Items.Add(_startupMenuItem);

        menu.Items.Add(new Forms.ToolStripSeparator());

        var settingsItem = new Forms.ToolStripMenuItem("Settings...");
        settingsItem.Click += (_, _) => OpenSettings();
        menu.Items.Add(settingsItem);

        menu.Items.Add(new Forms.ToolStripSeparator());

        var exitItem = new Forms.ToolStripMenuItem("Exit SysWidgets");
        exitItem.Click += (_, _) => ExitApplication();
        menu.Items.Add(exitItem);

        _trayIcon = new Forms.NotifyIcon
        {
            Icon = TrayIconFactory.Create(),
            Visible = true,
            Text = "SysWidgets",
            ContextMenuStrip = menu
        };
    }

    private void OpenSettings()
    {
        if (_settingsWindow != null)
        {
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow(this);
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }

    private Forms.ToolStripMenuItem AddToggleItem(Forms.ContextMenuStrip menu, string text, bool initiallyChecked, WidgetShellWindow window)
    {
        var item = new Forms.ToolStripMenuItem(text)
        {
            CheckOnClick = false,
            Checked = initiallyChecked
        };
        item.Click += (_, _) =>
        {
            item.Checked = !item.Checked;
            if (item.Checked)
            {
                window.Show();
            }
            else
            {
                window.Hide();
            }
            SaveSettings();
        };
        menu.Items.Add(item);
        return item;
    }

    private void SyncTrayCheckState()
    {
        if (_diskMenuItem != null) _diskMenuItem.Checked = _diskWindow?.IsVisible ?? false;
        if (_networkMenuItem != null) _networkMenuItem.Checked = _networkWindow?.IsVisible ?? false;
        if (_performanceMenuItem != null) _performanceMenuItem.Checked = _performanceWindow?.IsVisible ?? false;
    }

    private void SyncThemeMenuChecks()
    {
        foreach (var item in _themeMenuItems)
        {
            item.Checked = (string?)item.Tag == ThemeManager.CurrentThemeName;
        }
    }

    private static void ApplyStartupRegistration(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryKey, writable: true);
            if (key == null) return;

            if (enable)
            {
                var exePath = Environment.ProcessPath ?? Environment.GetCommandLineArgs()[0];
                key.SetValue(RunValueName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(RunValueName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // registry access can fail in locked-down environments; ignore
        }
    }

    private void RequestDebouncedSave()
    {
        _saveDebounceTimer.Stop();
        _saveDebounceTimer.Start();
    }

    #region ISettingsHost

    public void SetWidgetVisible(string key, bool visible)
    {
        var window = WindowForKey(key);
        if (window == null) return;

        if (visible) window.Show(); else window.Hide();
        SyncTrayCheckState();
        SaveSettings();
    }

    public void SetRefreshInterval(string key, int seconds)
    {
        seconds = Math.Max(1, seconds);
        var window = WindowForKey(key);
        window?.SetRefreshInterval(TimeSpan.FromSeconds(seconds));

        switch (key)
        {
            case "disk": _settings.Disk.RefreshSeconds = seconds; break;
            case "network": _settings.Network.RefreshSeconds = seconds; break;
            case "performance": _settings.Performance.RefreshSeconds = seconds; break;
        }

        RequestDebouncedSave();
    }

    public void SetMasterOpacity(double opacity)
    {
        opacity = Math.Clamp(opacity, 0.2, 1.0);
        _settings.MasterOpacity = opacity;

        if (_diskWindow != null) _diskWindow.Opacity = opacity;
        if (_networkWindow != null) _networkWindow.Opacity = opacity;
        if (_performanceWindow != null) _performanceWindow.Opacity = opacity;

        RequestDebouncedSave();
    }

    public void SetShowWidgetBackground(bool enabled)
    {
        _settings.ShowWidgetBackground = enabled;

        _diskWindow?.SetBackgroundEnabled(enabled);
        _networkWindow?.SetBackgroundEnabled(enabled);
        _performanceWindow?.SetBackgroundEnabled(enabled);

        SaveSettings();
    }

    public void SetStartWithWindows(bool enabled)
    {
        _settings.StartWithWindows = enabled;
        ApplyStartupRegistration(enabled);
        if (_startupMenuItem != null) _startupMenuItem.Checked = enabled;
        SaveSettings();
    }

    public void SetWidgetBoardHotkey(bool enabled)
    {
        _settings.WidgetBoardHotkeyEnabled = enabled;
        EnableWidgetBoardHotkey(enabled);
        SaveSettings();
    }

    private WidgetShellWindow? WindowForKey(string key) => key switch
    {
        "disk" => _diskWindow,
        "network" => _networkWindow,
        "performance" => _performanceWindow,
        _ => null
    };

    #endregion

    #region Widget board hotkey (Ctrl+Shift+W)

    private void EnableWidgetBoardHotkey(bool enable)
    {
        if (enable)
        {
            if (_hotkeySource != null) return;

            var parameters = new HwndSourceParameters("SysWidgetsHotkeyWindow")
            {
                WindowStyle = 0,
                ParentWindow = new IntPtr(-3) // HWND_MESSAGE: message-only window, never shown
            };
            _hotkeySource = new HwndSource(parameters);
            _hotkeySource.AddHook(HotkeyWndProc);

            const uint vkW = 0x57;
            NativeMethods.RegisterHotKey(_hotkeySource.Handle, HotkeyId, NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT, vkW);
        }
        else
        {
            if (_hotkeySource == null) return;

            NativeMethods.UnregisterHotKey(_hotkeySource.Handle, HotkeyId);
            _hotkeySource.RemoveHook(HotkeyWndProc);
            _hotkeySource.Dispose();
            _hotkeySource = null;
        }
    }

    private IntPtr HotkeyWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            ToggleAllWidgets();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void ToggleAllWidgets()
    {
        var windows = new[] { _diskWindow, _networkWindow, _performanceWindow };

        if (_preHotkeyVisibility == null)
        {
            _preHotkeyVisibility = new Dictionary<string, bool>();
            foreach (var w in windows)
            {
                if (w == null) continue;
                _preHotkeyVisibility[w.WidgetKey] = w.IsVisible;
                w.Hide();
            }
        }
        else
        {
            foreach (var w in windows)
            {
                if (w == null) continue;
                if (_preHotkeyVisibility.TryGetValue(w.WidgetKey, out var wasVisible) && wasVisible)
                    w.Show();
            }
            _preHotkeyVisibility = null;
        }

        SyncTrayCheckState();
    }

    #endregion

    private void SaveSettings()
    {
        if (_diskWindow != null) _settings.Disk = _diskWindow.CaptureState();
        if (_networkWindow != null) _settings.Network = _networkWindow.CaptureState();
        if (_performanceWindow != null) _settings.Performance = _performanceWindow.CaptureState();
        _settings.Theme = ThemeManager.CurrentThemeName;

        SettingsService.Save(_settings);
    }

    private void ExitApplication()
    {
        EnableWidgetBoardHotkey(false);
        SaveSettings();
        _settingsWindow?.Close();
        _trayIcon?.Dispose();
        Shutdown();
    }
}

