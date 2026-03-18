namespace OpenFX.Application.Models;

public sealed class ProjectionThemePreset
{
    public string Name { get; set; } = string.Empty;
    public ProjectionStyleSettings Settings { get; set; } = ProjectionStyleSettings.Default.Clone();

    public override string ToString() => Name;
}
