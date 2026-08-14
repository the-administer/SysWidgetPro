using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using SysWidgets.Core;

namespace SysWidgets.Controls;

/// <summary>
/// Frameless widget chrome: drag-to-move header, theme-aware context menu
/// (theme picker, lock, always-on-top, opacity, hide, exit) and hover-revealed pin/close
/// buttons. By default widgets float directly over the desktop with no background panel,
/// but an optional themed acrylic background can be toggled on via <see cref="SetBackgroundEnabled"/>.
/// </summary>
public partial class WidgetShellWindow : Window
{
    public string WidgetKey { get; }
    public bool IsLocked { get; private set; }

    private bool _showBackground;

    public event Action? RequestHide;
    public event Action? RequestExit;
    public event Action? SettingsChanged;

    public WidgetShellWindow(string widgetKey, string title, string iconGlyph, object content)
    {
        WidgetKey = widgetKey;
        InitializeComponent();

        TitleText.Text = title;
        IconGlyph.Text = iconGlyph;
        ContentHost.Content = content;

        BuildThemeMenu();
        ThemeManager.ThemeChanged += OnThemeChanged;

        SourceInitialized += (_, _) => ApplyBackgroundVisual();
        Closed += (_, _) => ThemeManager.ThemeChanged -= OnThemeChanged;
    }

    /// <summary>Shows/hides the themed acrylic background panel behind the widget content.</summary>
    public void SetBackgroundEnabled(bool enabled)
    {
        _showBackground = enabled;
        ApplyBackgroundVisual();
    }

    private void ApplyBackgroundVisual()
    {
        if (_showBackground)
        {
            RootBorder.Background = (Brush)FindResource("Widget.Background");
            RootBorder.BorderBrush = (Brush)FindResource("Widget.Border");
            RootBorder.BorderThickness = new Thickness(1);
            RootBorder.Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 8, Direction = 270, Opacity = 0.38, Color = Colors.Black };
            NativeMethods.EnableAcrylic(this, ThemeManager.GetAcrylicTint(), ThemeManager.GetAcrylicOpacity());
        }
        else
        {
            RootBorder.Background = Brushes.Transparent;
            RootBorder.ClearValue(Border.BorderBrushProperty);
            RootBorder.BorderThickness = new Thickness(0);
            RootBorder.Effect = null;
            NativeMethods.DisableAcrylic(this);
        }
    }

    /// <summary>Applies previously saved position/lock/topmost/opacity state.</summary>
    public void RestoreState(WidgetState state)
    {
        if (!double.IsNaN(state.Left) && !double.IsNaN(state.Top))
        {
            Left = state.Left;
            Top = state.Top;
        }

        SetLocked(state.Locked);

        Topmost = state.Topmost;
        TopMenuItem.IsChecked = state.Topmost;
        PinButton.Foreground = state.Topmost
            ? (System.Windows.Media.Brush)FindResource("Widget.Accent")
            : (System.Windows.Media.Brush)FindResource("Widget.TextSecondary");

        Opacity = state.Opacity > 0 ? state.Opacity : 1.0;
    }

    /// <summary>Captures the current position/lock/topmost/opacity state for persistence.</summary>
    public WidgetState CaptureState() => new()
    {
        Visible = IsVisible,
        Left = double.IsNaN(Left) ? 0 : Left,
        Top = double.IsNaN(Top) ? 0 : Top,
        Locked = IsLocked,
        Topmost = Topmost,
        Opacity = Opacity
    };

    public void SetLocked(bool locked)
    {
        IsLocked = locked;
        LockMenuItem.IsChecked = locked;
        HeaderGrid.Cursor = locked ? Cursors.Arrow : Cursors.SizeAll;
    }

    /// <summary>Forwards a new polling cadence to the hosted content, if it supports refreshing.</summary>
    public void SetRefreshInterval(TimeSpan interval)
    {
        if (ContentHost.Content is IRefreshableWidget refreshable)
            refreshable.SetRefreshInterval(interval);
    }

    private void OnThemeChanged()
    {
        RefreshThemeCheckmarks();
        if (_showBackground) ApplyBackgroundVisual();
    }

    private void BuildThemeMenu()
    {
        ThemeMenuRoot.Items.Clear();
        foreach (var theme in ThemeManager.Themes)
        {
            var item = new MenuItem
            {
                Header = theme.DisplayName,
                IsCheckable = true,
                Tag = theme.Name,
                IsChecked = theme.Name == ThemeManager.CurrentThemeName
            };
            item.Click += (_, _) =>
            {
                ThemeManager.Apply(theme.Name);
                SettingsChanged?.Invoke();
            };
            ThemeMenuRoot.Items.Add(item);
        }
    }

    private void RefreshThemeCheckmarks()
    {
        foreach (var obj in ThemeMenuRoot.Items)
        {
            if (obj is MenuItem item)
                item.IsChecked = (string?)item.Tag == ThemeManager.CurrentThemeName;
        }
    }

    #region Header interactions

    private void RootBorder_MouseEnter(object sender, MouseEventArgs e) => FadeHeaderButtons(1.0);
    private void RootBorder_MouseLeave(object sender, MouseEventArgs e) => FadeHeaderButtons(0.0);

    private void FadeHeaderButtons(double to)
    {
        var animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(140));
        HeaderButtons.BeginAnimation(OpacityProperty, animation);
        CloseButton.BeginAnimation(OpacityProperty, animation);
    }

    private void HeaderGrid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsLocked) return;
        try { DragMove(); } catch { /* ignore if state changed mid-drag */ }
    }

    private void RootBorder_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        RefreshThemeCheckmarks();
    }

    #endregion

    #region Context menu actions

    private void PinButton_Click(object sender, RoutedEventArgs e) => ToggleTopmost();

    private void TopMenuItem_Click(object sender, RoutedEventArgs e) => ToggleTopmost();

    private void ToggleTopmost()
    {
        Topmost = !Topmost;
        TopMenuItem.IsChecked = Topmost;
        PinButton.Foreground = Topmost
            ? (System.Windows.Media.Brush)FindResource("Widget.Accent")
            : (System.Windows.Media.Brush)FindResource("Widget.TextSecondary");
        SettingsChanged?.Invoke();
    }

    private void LockMenuItem_Click(object sender, RoutedEventArgs e)
    {
        SetLocked(LockMenuItem.IsChecked);
        SettingsChanged?.Invoke();
    }

    private void OpacityMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string tagValue } && double.TryParse(tagValue, out var value))
        {
            Opacity = value;
            SettingsChanged?.Invoke();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => RequestHide?.Invoke();

    private void HideMenuItem_Click(object sender, RoutedEventArgs e) => RequestHide?.Invoke();

    private void ExitMenuItem_Click(object sender, RoutedEventArgs e) => RequestExit?.Invoke();

    #endregion
}
