using System.Windows;
using OpenFX.Application.Services;

namespace OpenFX.Presentation.Wpf.Views;

public partial class ProjectionWindow : Window
{
    private IProjectionService? _projectionService;
    private readonly IProjectionSettingsService _projectionSettingsService;

    public ProjectionWindow(IProjectionSettingsService projectionSettingsService)
    {
        _projectionSettingsService = projectionSettingsService;
        InitializeComponent();
        Surface.StyleSettings = _projectionSettingsService.Current.Clone();
        _projectionSettingsService.SettingsChanged += OnSettingsChanged;
    }

    public void Bind(IProjectionService projectionService)
    {
        if (_projectionService is not null)
        {
            _projectionService.StateChanged -= OnStateChanged;
        }

        _projectionService = projectionService;
        _projectionService.StateChanged += OnStateChanged;
        Surface.ContentState = _projectionService.LiveContent;
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            if (_projectionService is not null)
            {
                Surface.ContentState = _projectionService.LiveContent;
            }
        });
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(() => Surface.StyleSettings = _projectionSettingsService.Current.Clone());
    }
}
