using OpenFX.Application.Services;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;

namespace OpenFX.Application.UseCases;

public sealed class ImportBibleUseCase(IBibleImportService importService, IBibleRepository bibleRepository)
{
    public async Task<Bible> ImportFromSqliteAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var (bible, verses) = await importService.ImportFromSqliteAsync(filePath, cancellationToken);
        await bibleRepository.ImportAsync(bible, verses, cancellationToken);
        return bible;
    }

    public async Task<Bible> ImportFromHtmlAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var (bible, verses) = await importService.ImportFromHtmlAsync(filePath, cancellationToken);
        await bibleRepository.ImportAsync(bible, verses, cancellationToken);
        return bible;
    }

    public async Task<Bible> ImportFromCsvAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var (bible, verses) = await importService.ImportFromCsvAsync(filePath, cancellationToken);
        await bibleRepository.ImportAsync(bible, verses, cancellationToken);
        return bible;
    }
}
