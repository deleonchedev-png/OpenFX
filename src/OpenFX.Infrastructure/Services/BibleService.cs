using OpenFX.Application.Services;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;

namespace OpenFX.Infrastructure.Services;

public sealed class BibleService(IBibleRepository bibleRepository, ICacheService cacheService) : IBibleService
{
    public Task<IReadOnlyList<Bible>> GetBiblesAsync(CancellationToken cancellationToken = default)
        => bibleRepository.GetBiblesAsync(cancellationToken);

    public async Task<IReadOnlyList<BibleVerse>> SearchVersesAsync(Guid bibleId, string query, int maxResults = 25, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"verse-search:{bibleId}:{query}:{maxResults}";
        if (cacheService.TryGetValue<IReadOnlyList<BibleVerse>>(cacheKey, out var cached) && cached is not null)
        {
            return cached;
        }

        var result = await bibleRepository.SearchVersesAsync(bibleId, query, maxResults, cancellationToken);
        cacheService.Set(cacheKey, result, TimeSpan.FromMinutes(5));
        return result;
    }

    public async Task<BibleVerse?> GetVerseAsync(Guid bibleId, string book, int chapter, int verseNumber, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"verse:{bibleId}:{book}:{chapter}:{verseNumber}";
        if (cacheService.TryGetValue<BibleVerse>(cacheKey, out var cached) && cached is not null)
        {
            return cached;
        }

        var verse = await bibleRepository.GetVerseAsync(bibleId, book, chapter, verseNumber, cancellationToken);
        if (verse is not null)
        {
            cacheService.Set(cacheKey, verse, TimeSpan.FromMinutes(30));
        }

        return verse;
    }
}
