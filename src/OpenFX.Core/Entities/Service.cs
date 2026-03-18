namespace OpenFX.Core.Entities;

public sealed class Service
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? ThemePresetName { get; set; }
    public IReadOnlyList<ServiceItem> Items { get; set; } = Array.Empty<ServiceItem>();
}
