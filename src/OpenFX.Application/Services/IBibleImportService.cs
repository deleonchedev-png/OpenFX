using OpenFX.Core.Entities;

namespace OpenFX.Application.Services;

public interface IBibleImportService
{
    Task<(Bible Bible, IReadOnlyList<BibleVerse> Verses)> ImportFromSqliteAsync(string filePath, CancellationToken cancellationToken = default);
    Task<(Bible Bible, IReadOnlyList<BibleVerse> Verses)> ImportFromHtmlAsync(string filePath, CancellationToken cancellationToken = default);
    Task<(Bible Bible, IReadOnlyList<BibleVerse> Verses)> ImportFromCsvAsync(string filePath, CancellationToken cancellationToken = default);
}
