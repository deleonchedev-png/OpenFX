using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using OpenFX.Application.Models;
using OpenFX.Application.Services;
using OpenFX.Presentation.Wpf.Views;

namespace OpenFX.Presentation.Wpf.Services;

public sealed class ProjectionService(IServiceProvider serviceProvider) : IProjectionService
{
    private ProjectionWindow? _projectionWindow;

    public ProjectionContent PreviewContent { get; private set; } = ProjectionContent.Empty;
    public ProjectionContent LiveContent { get; private set; } = ProjectionContent.Empty;
    public bool IsProjectionOpen => _projectionWindow is not null;

    public event EventHandler? StateChanged;

    public Task OpenProjectionAsync(DisplayMonitor monitor, CancellationToken cancellationToken = default)
    {
        return System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            if (_projectionWindow is not null)
            {
                PositionWindow(_projectionWindow, monitor);
                _projectionWindow.Focus();
                return;
            }

            _projectionWindow = serviceProvider.GetRequiredService<ProjectionWindow>();
            _projectionWindow.Bind(this);
            PositionWindow(_projectionWindow, monitor);
            _projectionWindow.Closed += (_, _) => _projectionWindow = null;
            _projectionWindow.Show();
        }).Task;
    }

    public Task CloseProjectionAsync()
    {
        return System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            _projectionWindow?.Close();
            _projectionWindow = null;
        }).Task;
    }

    public Task ShowPreviewAsync(ProjectionContent content)
    {
        PreviewContent = content;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task ProjectAsync(ProjectionContent content)
    {
        LiveContent = content;
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public Task BlackoutAsync()
    {
        LiveContent = new ProjectionContent
        {
            Kind = ProjectionContentKind.Blackout,
            Title = string.Empty,
            Body = string.Empty
        };
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    private static void PositionWindow(Window window, DisplayMonitor monitor)
    {
        window.WindowStyle = WindowStyle.None;
        window.ResizeMode = ResizeMode.NoResize;
        window.WindowState = WindowState.Normal;
        window.Left = monitor.Left;
        window.Top = monitor.Top;
        window.Width = monitor.Width;
        window.Height = monitor.Height;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
    }
}
