namespace OpenFX.Core.Entities;

public sealed class BibleVerse
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BibleId { get; set; }
    public string Book { get; set; } = string.Empty;
    public int Chapter { get; set; }
    public int VerseNumber { get; set; }
    public string Text { get; set; } = string.Empty;

    public string Reference => $"{Book} {Chapter}:{VerseNumber}";
}
