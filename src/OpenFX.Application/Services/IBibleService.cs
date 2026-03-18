using OpenFX.Core.Entities;

namespace OpenFX.Application.Services;

public interface IBibleService
{
    Task<IReadOnlyList<Bible>> GetBiblesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BibleVerse>> SearchVersesAsync(Guid bibleId, string query, int maxResults = 25, CancellationToken cancellationToken = default);
    Task<BibleVerse?> GetVerseAsync(Guid bibleId, string book, int chapter, int verseNumber, CancellationToken cancellationToken = default);
}
