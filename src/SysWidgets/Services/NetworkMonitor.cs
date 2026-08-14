using System;
using System.Net.NetworkInformation;

namespace SysWidgets.Services;

/// <summary>
/// Samples total bytes sent/received across all active, non-loopback network
/// interfaces and converts deltas between calls into a bytes-per-second rate.
/// </summary>
public sealed class NetworkMonitor
{
    private long _lastSent;
    private long _lastReceived;
    private DateTime _lastSampleUtc;
    private bool _initialized;

    public (double uploadBytesPerSec, double downloadBytesPerSec) Sample()
    {
        long sent = 0, received = 0;

        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up) continue;
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;

            var stats = nic.GetIPv4Statistics();
            sent += stats.BytesSent;
            received += stats.BytesReceived;
        }

        var now = DateTime.UtcNow;

        if (!_initialized)
        {
            _lastSent = sent;
            _lastReceived = received;
            _lastSampleUtc = now;
            _initialized = true;
            return (0, 0);
        }

        var elapsed = (now - _lastSampleUtc).TotalSeconds;
        if (elapsed <= 0) elapsed = 1;

        double uploadRate = Math.Max(0, sent - _lastSent) / elapsed;
        double downloadRate = Math.Max(0, received - _lastReceived) / elapsed;

        _lastSent = sent;
        _lastReceived = received;
        _lastSampleUtc = now;

        return (uploadRate, downloadRate);
    }

    public static string FormatRate(double bytesPerSecond)
    {
        double bits = bytesPerSecond * 8;
        string[] units = ["bps", "Kbps", "Mbps", "Gbps"];
        int i = 0;
        while (bits >= 1000 && i < units.Length - 1)
        {
            bits /= 1000;
            i++;
        }
        return $"{bits:0.#} {units[i]}";
    }
}
