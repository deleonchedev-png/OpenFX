using OpenFX.Application.Models;

namespace OpenFX.Application.Services;

public interface IProjectionService
{
    ProjectionContent PreviewContent { get; }
    ProjectionContent LiveContent { get; }
    bool IsProjectionOpen { get; }

    event EventHandler? StateChanged;

    Task OpenProjectionAsync(DisplayMonitor monitor, CancellationToken cancellationToken = default);
    Task CloseProjectionAsync();
    Task ShowPreviewAsync(ProjectionContent content);
    Task ProjectAsync(ProjectionContent content);
    Task BlackoutAsync();
}
