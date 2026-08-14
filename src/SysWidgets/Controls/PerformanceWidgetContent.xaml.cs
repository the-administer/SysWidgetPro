using System;
using System.Windows.Controls;
using System.Windows.Threading;
using SysWidgets.Services;

namespace SysWidgets.Controls;

/// <summary>Live CPU and physical memory usage with animated-width meter bars.</summary>
public partial class PerformanceWidgetContent : UserControl, IRefreshableWidget
{
    private const double TrackWidth = 210;
    private readonly SystemMonitor _monitor = new();
    private readonly DispatcherTimer _timer;

    public PerformanceWidgetContent()
    {
        InitializeComponent();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Tick();

        Loaded += (_, _) => { _monitor.SampleCpuPercent(); _timer.Start(); };
        Unloaded += (_, _) => _timer.Stop();
    }

    public void SetRefreshInterval(TimeSpan interval) => _timer.Interval = interval;

    private void Tick()
    {
        double cpu = _monitor.SampleCpuPercent();
        var (memPercent, totalBytes, availableBytes) = _monitor.SampleMemory();

        CpuPercentText.Text = $"{cpu:0}%";
        CpuFill.Width = Math.Clamp(cpu / 100.0, 0, 1) * TrackWidth;

        MemoryPercentText.Text = $"{memPercent:0}%";
        MemoryFill.Width = Math.Clamp(memPercent / 100.0, 0, 1) * TrackWidth;

        double totalGb = totalBytes / 1024.0 / 1024.0 / 1024.0;
        double usedGb = totalGb - availableBytes / 1024.0 / 1024.0 / 1024.0;
        MemoryDetailText.Text = $"{usedGb:0.#} GB / {totalGb:0.#} GB used";
    }
}
