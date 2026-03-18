using System.IO;
using System.Text.Json;
using OpenFX.Application.Models;
using OpenFX.Application.Services;

namespace OpenFX.Presentation.Wpf.Services;

public sealed class ProjectionSettingsService : IProjectionSettingsService
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public ProjectionSettingsService(string filePath)
    {
        _filePath = filePath;
    }

    public ProjectionStyleSettings Current { get; private set; } = ProjectionStyleSettings.Default.Clone();

    public event EventHandler? SettingsChanged;

    public async Task<ProjectionStyleSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            Current = ProjectionStyleSettings.Default.Clone();
            await SaveAsync(Current, cancellationToken);
            return Current.Clone();
        }

        await using var stream = File.OpenRead(_filePath);
        Current = (await JsonSerializer.DeserializeAsync<ProjectionStyleSettings>(stream, _jsonOptions, cancellationToken))
                  ?? ProjectionStyleSettings.Default.Clone();

        SettingsChanged?.Invoke(this, EventArgs.Empty);
        return Current.Clone();
    }

    public async Task SaveAsync(ProjectionStyleSettings settings, CancellationToken cancellationToken = default)
    {
        Current = settings.Clone();
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, Current, _jsonOptions, cancellationToken);
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task ResetAsync(CancellationToken cancellationToken = default)
        => SaveAsync(ProjectionStyleSettings.Default, cancellationToken);
}
