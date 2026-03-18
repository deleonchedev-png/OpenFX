using Dapper;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;
using OpenFX.Infrastructure.Persistence;

namespace OpenFX.Infrastructure.Repositories;

public sealed class MediaAssetRepository(SqliteConnectionFactory connectionFactory) : IMediaAssetRepository
{
    public async Task<IReadOnlyList<MediaAsset>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT Id, Name, FilePath, AssetType, CreatedAt FROM MediaAssets ORDER BY CreatedAt DESC;";
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<MediaAsset>(new CommandDefinition(sql, cancellationToken: cancellationToken))).ToList();
    }

    public async Task<IReadOnlyList<MediaAsset>> GetByTypeAsync(MediaAssetType type, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, Name, FilePath, AssetType, CreatedAt
            FROM MediaAssets
            WHERE AssetType = @type
            ORDER BY CreatedAt DESC;
            """;
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        return (await connection.QueryAsync<MediaAsset>(new CommandDefinition(sql, new { type }, cancellationToken: cancellationToken))).ToList();
    }

    public async Task UpsertAsync(MediaAsset asset, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO MediaAssets (Id, Name, FilePath, AssetType, CreatedAt)
            VALUES (@Id, @Name, @FilePath, @AssetType, @CreatedAt)
            ON CONFLICT(Id) DO UPDATE SET
                Name = excluded.Name,
                FilePath = excluded.FilePath,
                AssetType = excluded.AssetType,
                CreatedAt = excluded.CreatedAt;
            """;
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(sql, asset, cancellationToken: cancellationToken));
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM MediaAssets WHERE Id = @id;", new { id }, cancellationToken: cancellationToken));
    }
}
