using OpenFX.Core.Entities;

namespace OpenFX.Core.Repositories;

public interface IBibleRepository
{
    Task<IReadOnlyList<Bible>> GetBiblesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BibleVerse>> SearchVersesAsync(Guid bibleId, string query, int maxResults, CancellationToken cancellationToken = default);
    Task<BibleVerse?> GetVerseAsync(Guid bibleId, string book, int chapter, int verseNumber, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BibleVerse>> GetVerseRangeAsync(Guid bibleId, string book, int chapter, int startVerse, int endVerse, CancellationToken cancellationToken = default);
    Task ImportAsync(Bible bible, IReadOnlyList<BibleVerse> verses, CancellationToken cancellationToken = default);
}
