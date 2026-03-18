namespace OpenFX.Core.Entities;

public sealed class SongSection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SongId { get; set; }
    public string Label { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public string Content { get; set; } = string.Empty;
}
