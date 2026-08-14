using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SysWidgets.Services;

namespace SysWidgets.Controls;

/// <summary>Lists free/used space for every ready drive with a slim meter bar per row.</summary>
public partial class DiskWidgetContent : UserControl, IRefreshableWidget
{
    private const double TrackWidth = 210;
    private readonly DispatcherTimer _timer;

    public DiskWidgetContent()
    {
        InitializeComponent();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _timer.Tick += (_, _) => Refresh();

        Loaded += (_, _) => { Refresh(); _timer.Start(); };
        Unloaded += (_, _) => _timer.Stop();
    }

    public void SetRefreshInterval(TimeSpan interval) => _timer.Interval = interval;

    private void Refresh()
    {
        var drives = DiskMonitor.GetDrives();
        RowsPanel.Children.Clear();

        if (drives.Count == 0)
        {
            RowsPanel.Children.Add(new TextBlock
            {
                Text = "No drives found",
                Foreground = (Brush)FindResource("Widget.TextSecondary"),
                FontSize = 12
            });
            return;
        }

        foreach (var drive in drives)
        {
            RowsPanel.Children.Add(BuildRow(drive));
        }
    }

    private FrameworkElement BuildRow(DriveSpaceInfo drive)
    {
        var container = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };

        var headerGrid = new Grid();
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var nameText = new TextBlock
        {
            Text = $"{drive.Name}  {drive.Label}",
            Foreground = (Brush)FindResource("Widget.TextPrimary"),
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetColumn(nameText, 0);

        var freeText = new TextBlock
        {
            Text = $"{DiskMonitor.FormatBytes(drive.FreeBytes)} free",
            Foreground = (Brush)FindResource("Widget.TextSecondary"),
            FontSize = 11.5,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        Grid.SetColumn(freeText, 1);

        headerGrid.Children.Add(nameText);
        headerGrid.Children.Add(freeText);

        var track = new Border
        {
            Style = (Style)FindResource("MeterTrackStyle"),
            Width = TrackWidth,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 6, 0, 0)
        };

        var fillBrushKey = drive.UsedFraction >= 0.9 ? "Widget.Danger" : "Widget.Accent";
        var fill = new Border
        {
            CornerRadius = new CornerRadius(4),
            Background = (Brush)FindResource(fillBrushKey),
            Width = Math.Clamp(drive.UsedFraction, 0, 1) * TrackWidth,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        track.Child = fill;

        var usedBytes = drive.TotalBytes - drive.FreeBytes;
        var detailText = new TextBlock
        {
            Text = $"{DiskMonitor.FormatBytes(usedBytes)} used of {DiskMonitor.FormatBytes(drive.TotalBytes)}",
            Foreground = (Brush)FindResource("Widget.TextSecondary"),
            FontSize = 10.5,
            Margin = new Thickness(0, 4, 0, 0)
        };

        container.Children.Add(headerGrid);
        container.Children.Add(track);
        container.Children.Add(detailText);

        return container;
    }
}
