using Dapper;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;
using OpenFX.Infrastructure.Persistence;

namespace OpenFX.Infrastructure.Repositories;

public sealed class BibleRepository(SqliteConnectionFactory connectionFactory) : IBibleRepository
{
    public async Task<IReadOnlyList<Bible>> GetBiblesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT Id, Name, Language FROM Bibles ORDER BY Name;";
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<Bible>(new CommandDefinition(sql, cancellationToken: cancellationToken))).ToList();
    }

    public async Task<IReadOnlyList<BibleVerse>> SearchVersesAsync(Guid bibleId, string query, int maxResults, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, BibleId, Book, Chapter, VerseNumber, Text
            FROM BibleVerses
            WHERE BibleId = @bibleId AND (Text LIKE @pattern OR Book LIKE @pattern)
            ORDER BY Book, Chapter, VerseNumber
            LIMIT @maxResults;
            """;

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<BibleVerse>(new CommandDefinition(sql, new
        {
            bibleId,
            pattern = $"%{query.Trim()}%",
            maxResults
        }, cancellationToken: cancellationToken))).ToList();
    }

    public async Task<BibleVerse?> GetVerseAsync(Guid bibleId, string book, int chapter, int verseNumber, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, BibleId, Book, Chapter, VerseNumber, Text
            FROM BibleVerses
            WHERE BibleId = @bibleId AND LOWER(Book) = LOWER(@book) AND Chapter = @chapter AND VerseNumber = @verseNumber
            LIMIT 1;
            """;

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<BibleVerse>(new CommandDefinition(sql, new
        {
            bibleId,
            book,
            chapter,
            verseNumber
        }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<BibleVerse>> GetVerseRangeAsync(
        Guid bibleId,
        string book,
        int chapter,
        int startVerse,
        int endVerse,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, BibleId, Book, Chapter, VerseNumber, Text
            FROM BibleVerses
            WHERE BibleId = @bibleId
              AND LOWER(Book) = LOWER(@book)
              AND Chapter = @chapter
              AND VerseNumber BETWEEN @startVerse AND @endVerse
            ORDER BY VerseNumber;
            """;

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<BibleVerse>(new CommandDefinition(sql, new
        {
            bibleId,
            book,
            chapter,
            startVerse,
            endVerse
        }, cancellationToken: cancellationToken))).ToList();
    }

    public async Task ImportAsync(Bible bible, IReadOnlyList<BibleVerse> verses, CancellationToken cancellationToken = default)
    {
        const string upsertBible = """
            INSERT INTO Bibles (Id, Name, Language)
            VALUES (@Id, @Name, @Language)
            ON CONFLICT(Id) DO UPDATE SET Name = excluded.Name, Language = excluded.Language;
            """;

        const string deleteVerses = "DELETE FROM BibleVerses WHERE BibleId = @BibleId;";
        const string insertVerse = """
            INSERT INTO BibleVerses (Id, BibleId, Book, Chapter, VerseNumber, Text)
            VALUES (@Id, @BibleId, @Book, @Chapter, @VerseNumber, @Text);
            """;

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(upsertBible, bible, transaction, cancellationToken: cancellationToken));
        await connection.ExecuteAsync(new CommandDefinition(deleteVerses, new { BibleId = bible.Id }, transaction, cancellationToken: cancellationToken));

        foreach (var verse in verses)
        {
            await connection.ExecuteAsync(new CommandDefinition(insertVerse, verse, transaction, cancellationToken: cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
