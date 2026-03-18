namespace OpenFX.Application.Models;

public sealed class DisplayMonitor
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required int Left { get; init; }
    public required int Top { get; init; }
    public required bool IsPrimary { get; init; }

    public override string ToString() => $"{Name} ({Width}x{Height})";
}
