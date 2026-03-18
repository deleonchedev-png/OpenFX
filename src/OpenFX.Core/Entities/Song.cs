namespace OpenFX.Core.Entities;

public sealed class Song
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public IReadOnlyList<SongSection> Sections { get; set; } = Array.Empty<SongSection>();
}
