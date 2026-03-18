namespace OpenFX.Core.Entities;

public sealed class ServiceItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ServiceId { get; set; }
    public int SortOrder { get; set; }
    public ServiceItemType ItemType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string? ThemePresetName { get; set; }
    public string? FilePath { get; set; }
    public Guid? ReferenceId { get; set; }
}
