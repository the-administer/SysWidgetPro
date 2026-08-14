using System;
using SysWidgets.Core;

namespace SysWidgets.Services;

/// <summary>Samples system-wide CPU usage (via GetSystemTimes deltas) and physical memory usage.</summary>
public sealed class SystemMonitor
{
    private ulong _lastIdle, _lastKernel, _lastUser;
    private bool _initialized;

    public double SampleCpuPercent()
    {
        var (idle, kernel, user) = NativeMethods.GetSystemTimeSnapshot();

        if (!_initialized)
        {
            _lastIdle = idle;
            _lastKernel = kernel;
            _lastUser = user;
            _initialized = true;
            return 0;
        }

        ulong idleDelta = idle - _lastIdle;
        ulong kernelDelta = kernel - _lastKernel;
        ulong userDelta = user - _lastUser;

        _lastIdle = idle;
        _lastKernel = kernel;
        _lastUser = user;

        ulong total = kernelDelta + userDelta;
        if (total == 0) return 0;

        double busy = total - idleDelta;
        double percent = busy / total * 100.0;
        return Math.Clamp(percent, 0, 100);
    }

    public (double usedPercent, ulong totalBytes, ulong availableBytes) SampleMemory() =>
        NativeMethods.GetMemoryStatus();
}
