using OpenFX.Core.Entities;

namespace OpenFX.Application.Models;

public sealed class ProjectionContent
{
    public static ProjectionContent Empty { get; } = new()
    {
        Kind = ProjectionContentKind.Empty,
        Title = "Sin contenido",
        Body = "Selecciona un elemento para vista previa o proyección."
    };

    public ProjectionContentKind Kind { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string? Footer { get; init; }
    public string? MediaPath { get; init; }
    public ServiceItemType? SourceType { get; init; }
}
