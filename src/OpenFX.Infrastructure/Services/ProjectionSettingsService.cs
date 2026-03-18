using System.IO;
using System.Text.Json;
using OpenFX.Application.Models;
using OpenFX.Application.Services;

namespace OpenFX.Infrastructure.Services;

public sealed class ProjectionSettingsService : IProjectionSettingsService
{
    private readonly string _filePath;
    private readonly string _presetsFilePath;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public ProjectionSettingsService(string filePath)
    {
        _filePath = filePath;
        _presetsFilePath = Path.Combine(Path.GetDirectoryName(filePath)!, "projection-theme-presets.json");
    }

    public ProjectionStyleSettings Current { get; private set; } = ProjectionStyleSettings.Default.Clone();
    public IReadOnlyList<ProjectionThemePreset> Presets { get; private set; } = Array.Empty<ProjectionThemePreset>();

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

        await LoadPresetsAsync(cancellationToken);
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

    public async Task<IReadOnlyList<ProjectionThemePreset>> LoadPresetsAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_presetsFilePath))
        {
            Presets = Array.Empty<ProjectionThemePreset>();
            return Presets;
        }

        await using var stream = File.OpenRead(_presetsFilePath);
        Presets = (await JsonSerializer.DeserializeAsync<List<ProjectionThemePreset>>(stream, _jsonOptions, cancellationToken))
                  ?? new List<ProjectionThemePreset>();
        return Presets;
    }

    public async Task SavePresetAsync(string name, ProjectionStyleSettings settings, CancellationToken cancellationToken = default)
    {
        var presets = (await LoadPresetsAsync(cancellationToken)).ToList();
        var existing = presets.FirstOrDefault(preset => string.Equals(preset.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            presets.Add(new ProjectionThemePreset { Name = name.Trim(), Settings = settings.Clone() });
        }
        else
        {
            existing.Settings = settings.Clone();
            existing.Name = name.Trim();
        }

        Presets = presets.OrderBy(preset => preset.Name).ToList();
        Directory.CreateDirectory(Path.GetDirectoryName(_presetsFilePath)!);
        await using var stream = File.Create(_presetsFilePath);
        await JsonSerializer.SerializeAsync(stream, Presets, _jsonOptions, cancellationToken);
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }
}
