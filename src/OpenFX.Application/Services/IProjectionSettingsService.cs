using OpenFX.Application.Models;

namespace OpenFX.Application.Services;

public interface IProjectionSettingsService
{
    ProjectionStyleSettings Current { get; }
    IReadOnlyList<ProjectionThemePreset> Presets { get; }
    event EventHandler? SettingsChanged;

    Task<ProjectionStyleSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(ProjectionStyleSettings settings, CancellationToken cancellationToken = default);
    Task ResetAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProjectionThemePreset>> LoadPresetsAsync(CancellationToken cancellationToken = default);
    Task SavePresetAsync(string name, ProjectionStyleSettings settings, CancellationToken cancellationToken = default);
}
