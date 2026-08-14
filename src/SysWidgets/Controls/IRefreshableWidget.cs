using System;

namespace SysWidgets.Controls;

/// <summary>Implemented by widget content controls that poll on a timer, so the refresh
/// cadence can be changed at runtime from the Settings window.</summary>
public interface IRefreshableWidget
{
    void SetRefreshInterval(TimeSpan interval);
}
