namespace SysWidgets.Core;

/// <summary>Callback surface the Settings window uses to apply changes back to the running app
/// (widget visibility, refresh cadence, master opacity, startup registration, the widget-board hotkey).</summary>
public interface ISettingsHost
{
    AppSettings Settings { get; }
    void SetWidgetVisible(string key, bool visible);
    void SetRefreshInterval(string key, int seconds);
    void SetMasterOpacity(double opacity);
    void SetShowWidgetBackground(bool enabled);
    void SetStartWithWindows(bool enabled);
    void SetWidgetBoardHotkey(bool enabled);
}
