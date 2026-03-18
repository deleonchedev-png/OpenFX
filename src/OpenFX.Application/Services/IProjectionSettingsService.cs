using OpenFX.Application.Models;

namespace OpenFX.Application.Services;

public interface IProjectionSettingsService
{
    ProjectionStyleSettings Current { get; }
    event EventHandler? SettingsChanged;

    Task<ProjectionStyleSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(ProjectionStyleSettings settings, CancellationToken cancellationToken = default);
    Task ResetAsync(CancellationToken cancellationToken = default);
}
