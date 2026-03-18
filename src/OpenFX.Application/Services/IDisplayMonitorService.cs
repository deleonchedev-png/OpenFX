using OpenFX.Application.Models;

namespace OpenFX.Application.Services;

public interface IDisplayMonitorService
{
    IReadOnlyList<DisplayMonitor> GetMonitors();
}
