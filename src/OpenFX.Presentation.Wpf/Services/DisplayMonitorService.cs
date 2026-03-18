using OpenFX.Application.Models;
using OpenFX.Application.Services;
using Screen = System.Windows.Forms.Screen;

namespace OpenFX.Presentation.Wpf.Services;

public sealed class DisplayMonitorService : IDisplayMonitorService
{
    public IReadOnlyList<DisplayMonitor> GetMonitors()
        => Screen.AllScreens.Select(screen => new DisplayMonitor
        {
            Id = screen.DeviceName,
            Name = screen.DeviceName,
            Width = screen.Bounds.Width,
            Height = screen.Bounds.Height,
            Left = screen.Bounds.Left,
            Top = screen.Bounds.Top,
            IsPrimary = screen.Primary
        }).ToList();
}
