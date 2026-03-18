using OpenFX.Application.Services;
using OpenFX.Core.Entities;

namespace OpenFX.Application.UseCases;

public sealed class SearchVerseUseCase(IBibleService bibleService)
{
    public Task<IReadOnlyList<BibleVerse>> ExecuteAsync(Guid bibleId, string query, int maxResults = 25, CancellationToken cancellationToken = default)
        => bibleService.SearchVersesAsync(bibleId, query, maxResults, cancellationToken);
}
