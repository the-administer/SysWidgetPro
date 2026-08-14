using System;

namespace SysWidgets.Core;

/// <summary>Persisted state for a single widget window.</summary>
public sealed class WidgetState
{
    public bool Visible { get; set; } = true;
    public double Left { get; set; } = double.NaN;
    public double Top { get; set; } = double.NaN;
    public bool Locked { get; set; }
    public bool Topmost { get; set; } = true;
    public double Opacity { get; set; } = 1.0;
    public int RefreshSeconds { get; set; } = 2;
}

/// <summary>Root settings object persisted to disk as JSON.</summary>
public sealed class AppSettings
{
    public string Theme { get; set; } = "Midnight";
    public bool StartWithWindows { get; set; }
    public bool ShowTaskbarIcons { get; set; }

    /// <summary>Global 0.2–1.0 translucency multiplier applied to every widget (most relevant for the Glass theme).</summary>
    public double MasterOpacity { get; set; } = 1.0;

    /// <summary>When true, widgets show a themed acrylic background panel instead of floating directly over the desktop.</summary>
    public bool ShowWidgetBackground { get; set; } = false;

    /// <summary>Enables the Ctrl+Shift+W global hotkey that shows/hides all widgets at once (a stand-in for the OS Widgets Board).</summary>
    public bool WidgetBoardHotkeyEnabled { get; set; } = true;

    public WidgetState Disk { get; set; } = new() { RefreshSeconds = 5 };
    public WidgetState Network { get; set; } = new() { RefreshSeconds = 1 };
    public WidgetState Performance { get; set; } = new() { Left = double.NaN, Top = double.NaN, RefreshSeconds = 1 };
}

