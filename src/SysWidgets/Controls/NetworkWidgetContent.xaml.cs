using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using SysWidgets.Services;

namespace SysWidgets.Controls;

/// <summary>Shows live upload/download throughput with a small auto-scaling sparkline per direction.</summary>
public partial class NetworkWidgetContent : UserControl, IRefreshableWidget
{
    private const int HistoryLength = 40;
    private const double SparkWidth = 210;
    private const double SparkHeight = 26;

    private readonly Queue<double> _uploadHistory = new();
    private readonly Queue<double> _downloadHistory = new();
    private readonly NetworkMonitor _monitor = new();
    private readonly DispatcherTimer _timer;

    public NetworkWidgetContent()
    {
        InitializeComponent();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Tick();

        Loaded += (_, _) => _timer.Start();
        Unloaded += (_, _) => _timer.Stop();
    }

    public void SetRefreshInterval(TimeSpan interval) => _timer.Interval = interval;

    private void Tick()
    {
        var (up, down) = _monitor.Sample();

        UploadRateText.Text = NetworkMonitor.FormatRate(up);
        DownloadRateText.Text = NetworkMonitor.FormatRate(down);

        PushSample(_uploadHistory, up);
        PushSample(_downloadHistory, down);

        DrawSparkline(UploadSparkline, _uploadHistory);
        DrawSparkline(DownloadSparkline, _downloadHistory);
    }

    private static void PushSample(Queue<double> queue, double value)
    {
        queue.Enqueue(value);
        while (queue.Count > HistoryLength) queue.Dequeue();
    }

    private static void DrawSparkline(Polyline line, Queue<double> history)
    {
        if (history.Count < 2)
        {
            line.Points.Clear();
            return;
        }

        var values = history.ToArray();
        double max = Math.Max(values.Max(), 1);
        double step = SparkWidth / (HistoryLength - 1);
        double startX = SparkWidth - (values.Length - 1) * step;

        var points = new PointCollection(values.Length);
        for (int i = 0; i < values.Length; i++)
        {
            double x = startX + i * step;
            double y = SparkHeight - values[i] / max * SparkHeight;
            points.Add(new System.Windows.Point(x, y));
        }

        line.Points = points;
    }
}
