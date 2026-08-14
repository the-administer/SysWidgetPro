using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using SysWidgets.Core;

namespace SysWidgets.Controls;

/// <summary>
/// Small always-on-top control panel: pick a theme, drag the global opacity slider
/// (most useful with the transparent Glass theme), tune per-widget refresh cadence,
/// toggle widget visibility/startup, and enable the Ctrl+Shift+W "widget board" hotkey.
/// </summary>
public partial class SettingsWindow : Window
{
    private readonly ISettingsHost _host;
    private bool _loaded;

    public SettingsWindow(ISettingsHost host)
    {
        _host = host;
        InitializeComponent();

        SourceInitialized += (_, _) => NativeMethods.EnableAcrylic(this, ThemeManager.GetAcrylicTint(), ThemeManager.GetAcrylicOpacity());
        ThemeManager.ThemeChanged += OnThemeChanged;
        Closed += (_, _) => ThemeManager.ThemeChanged -= OnThemeChanged;

        BuildThemeSwatches();
        LoadFromSettings();
        _loaded = true;
    }

    private void LoadFromSettings()
    {
        var s = _host.Settings;

        OpacitySlider.Value = s.MasterOpacity;
        OpacityValueText.Text = $"{s.MasterOpacity:P0}";
        ShowBackgroundCheck.IsChecked = s.ShowWidgetBackground;

        DiskIntervalSlider.Value = s.Disk.RefreshSeconds;
        NetworkIntervalSlider.Value = s.Network.RefreshSeconds;
        PerformanceIntervalSlider.Value = s.Performance.RefreshSeconds;
        DiskIntervalText.Text = $"{s.Disk.RefreshSeconds}s";
        NetworkIntervalText.Text = $"{s.Network.RefreshSeconds}s";
        PerformanceIntervalText.Text = $"{s.Performance.RefreshSeconds}s";

        DiskVisibleCheck.IsChecked = s.Disk.Visible;
        NetworkVisibleCheck.IsChecked = s.Network.Visible;
        PerformanceVisibleCheck.IsChecked = s.Performance.Visible;

        StartWithWindowsCheck.IsChecked = s.StartWithWindows;
        HotkeyCheck.IsChecked = s.WidgetBoardHotkeyEnabled;
    }

    private void OnThemeChanged()
    {
        NativeMethods.EnableAcrylic(this, ThemeManager.GetAcrylicTint(), ThemeManager.GetAcrylicOpacity());
        RefreshSwatchSelection();
    }

    #region Theme swatches

    private void BuildThemeSwatches()
    {
        ThemePanel.Children.Clear();

        foreach (var theme in ThemeManager.Themes)
        {
            var preview = new ResourceDictionary { Source = theme.ResourceUri };
            var background = preview["Widget.Background"] as Brush ?? Brushes.Gray;
            var accent = preview["Widget.Accent"] as Brush ?? Brushes.White;

            var swatch = new Border
            {
                Width = 62,
                Height = 46,
                Margin = new Thickness(0, 0, 8, 10),
                CornerRadius = new CornerRadius(10),
                Background = background,
                BorderBrush = accent,
                BorderThickness = new Thickness(theme.Name == ThemeManager.CurrentThemeName ? 2 : 1),
                Cursor = Cursors.Hand,
                Tag = theme.Name,
                ToolTip = theme.DisplayName
            };

            var dot = new Ellipse
            {
                Width = 12,
                Height = 12,
                Fill = accent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            swatch.Child = dot;

            swatch.MouseLeftButtonUp += (_, _) =>
            {
                ThemeManager.Apply(theme.Name);
                _host.Settings.Theme = theme.Name;
            };

            ThemePanel.Children.Add(swatch);
        }
    }

    private void RefreshSwatchSelection()
    {
        foreach (var child in ThemePanel.Children)
        {
            if (child is Border { Tag: string themeName } border)
            {
                border.BorderThickness = new Thickness(themeName == ThemeManager.CurrentThemeName ? 2 : 1);
            }
        }
    }

    #endregion

    #region Header

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        try { DragMove(); } catch { /* ignore */ }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    #endregion

    #region Controls

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loaded) return;
        OpacityValueText.Text = $"{e.NewValue:P0}";
        _host.SetMasterOpacity(e.NewValue);
    }

    private void ShowBackgroundCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loaded) return;
        _host.SetShowWidgetBackground(ShowBackgroundCheck.IsChecked == true);
    }

    private void DiskIntervalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loaded) return;
        int seconds = (int)Math.Round(e.NewValue);
        DiskIntervalText.Text = $"{seconds}s";
        _host.SetRefreshInterval("disk", seconds);
    }

    private void NetworkIntervalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loaded) return;
        int seconds = (int)Math.Round(e.NewValue);
        NetworkIntervalText.Text = $"{seconds}s";
        _host.SetRefreshInterval("network", seconds);
    }

    private void PerformanceIntervalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_loaded) return;
        int seconds = (int)Math.Round(e.NewValue);
        PerformanceIntervalText.Text = $"{seconds}s";
        _host.SetRefreshInterval("performance", seconds);
    }

    private void WidgetVisibilityCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loaded) return;
        if (sender != DiskVisibleCheck && sender != NetworkVisibleCheck && sender != PerformanceVisibleCheck) return;

        _host.SetWidgetVisible("disk", DiskVisibleCheck.IsChecked == true);
        _host.SetWidgetVisible("network", NetworkVisibleCheck.IsChecked == true);
        _host.SetWidgetVisible("performance", PerformanceVisibleCheck.IsChecked == true);
    }

    private void StartWithWindowsCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loaded) return;
        _host.SetStartWithWindows(StartWithWindowsCheck.IsChecked == true);
    }

    private void HotkeyCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loaded) return;
        _host.SetWidgetBoardHotkey(HotkeyCheck.IsChecked == true);
    }

    #endregion
}
