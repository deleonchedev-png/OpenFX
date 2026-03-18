using Dapper;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;
using OpenFX.Infrastructure.Persistence;

namespace OpenFX.Infrastructure.Repositories;

public sealed class SongRepository(SqliteConnectionFactory connectionFactory) : ISongRepository
{
    public async Task<IReadOnlyList<Song>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var pattern = $"%{query.Trim()}%";
        const string sql = """
            SELECT Id, Title, Author
            FROM Songs
            WHERE Title LIKE @pattern OR Author LIKE @pattern
            ORDER BY Title;
            """;

        return await LoadSongsAsync(sql, new { pattern }, cancellationToken);
    }

    public Task<IReadOnlyList<Song>> GetAllAsync(CancellationToken cancellationToken = default)
        => LoadSongsAsync("SELECT Id, Title, Author FROM Songs ORDER BY Title;", null, cancellationToken);

    public async Task<Song?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var songs = await LoadSongsAsync("SELECT Id, Title, Author FROM Songs WHERE Id = @id;", new { id }, cancellationToken);
        return songs.SingleOrDefault();
    }

    public async Task UpsertAsync(Song song, CancellationToken cancellationToken = default)
    {
        const string upsertSong = """
            INSERT INTO Songs (Id, Title, Author)
            VALUES (@Id, @Title, @Author)
            ON CONFLICT(Id) DO UPDATE SET Title = excluded.Title, Author = excluded.Author;
            """;

        const string deleteSections = "DELETE FROM SongSections WHERE SongId = @SongId;";
        const string insertSection = """
            INSERT INTO SongSections (Id, SongId, Label, SortOrder, Content)
            VALUES (@Id, @SongId, @Label, @SortOrder, @Content);
            """;

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(upsertSong, song, transaction, cancellationToken: cancellationToken));
        await connection.ExecuteAsync(new CommandDefinition(deleteSections, new { SongId = song.Id }, transaction, cancellationToken: cancellationToken));

        foreach (var section in song.Sections)
        {
            await connection.ExecuteAsync(new CommandDefinition(insertSection, section, transaction, cancellationToken: cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM Songs WHERE Id = @id;", new { id }, cancellationToken: cancellationToken));
    }

    private async Task<IReadOnlyList<Song>> LoadSongsAsync(string sql, object? parameters, CancellationToken cancellationToken)
    {
        const string sectionSql = """
            SELECT Id, SongId, Label, SortOrder, Content
            FROM SongSections
            WHERE SongId IN @Ids
            ORDER BY SortOrder;
            """;

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        var songs = (await connection.QueryAsync<Song>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        if (songs.Count == 0)
        {
            return songs;
        }

        var sections = (await connection.QueryAsync<SongSection>(new CommandDefinition(sectionSql, new { Ids = songs.Select(song => song.Id).ToArray() }, cancellationToken: cancellationToken)))
            .GroupBy(section => section.SongId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<SongSection>)group.OrderBy(section => section.SortOrder).ToList());

        foreach (var song in songs)
        {
            song.Sections = sections.GetValueOrDefault(song.Id, Array.Empty<SongSection>());
        }

        return songs;
    }
}
