using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace SysWidgets.Services;

public sealed class DriveSpaceInfo
{
    public required string Name { get; init; }
    public required string Label { get; init; }
    public long TotalBytes { get; init; }
    public long FreeBytes { get; init; }
    public double UsedFraction => TotalBytes <= 0 ? 0 : 1.0 - (double)FreeBytes / TotalBytes;
}

/// <summary>Reads free/total space for all ready fixed &amp; removable drives.</summary>
public static class DiskMonitor
{
    public static List<DriveSpaceInfo> GetDrives()
    {
        var result = new List<DriveSpaceInfo>();

        foreach (var drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady) continue;
            if (drive.DriveType is not (DriveType.Fixed or DriveType.Removable)) continue;

            try
            {
                var label = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? "Local Disk" : drive.VolumeLabel;
                result.Add(new DriveSpaceInfo
                {
                    Name = drive.Name.TrimEnd('\\'),
                    Label = label,
                    TotalBytes = drive.TotalSize,
                    FreeBytes = drive.AvailableFreeSpace
                });
            }
            catch (IOException)
            {
                // drive not accessible right now (e.g. card reader with no media) - skip
            }
        }

        return result.OrderBy(d => d.Name).ToList();
    }

    public static string FormatBytes(long bytes)
    {
        double value = bytes;
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        int i = 0;
        while (value >= 1024 && i < units.Length - 1)
        {
            value /= 1024;
            i++;
        }
        return $"{value:0.#} {units[i]}";
    }
}
