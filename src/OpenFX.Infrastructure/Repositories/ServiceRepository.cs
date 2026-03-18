using Dapper;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;
using OpenFX.Infrastructure.Persistence;

namespace OpenFX.Infrastructure.Repositories;

public sealed class ServiceRepository(SqliteConnectionFactory connectionFactory) : IServiceRepository
{
    public async Task<IReadOnlyList<Service>> GetAllAsync(CancellationToken cancellationToken = default)
        => await LoadServicesAsync("SELECT Id, Name, CreatedAt, ThemePresetName FROM Services ORDER BY CreatedAt DESC;", null, cancellationToken);

    public async Task<Service?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var services = await LoadServicesAsync("SELECT Id, Name, CreatedAt, ThemePresetName FROM Services WHERE Id = @id;", new { id }, cancellationToken);
        return services.SingleOrDefault();
    }

    public async Task UpsertAsync(Service service, CancellationToken cancellationToken = default)
    {
        const string upsertService = """
            INSERT INTO Services (Id, Name, CreatedAt, ThemePresetName)
            VALUES (@Id, @Name, @CreatedAt, @ThemePresetName)
            ON CONFLICT(Id) DO UPDATE SET Name = excluded.Name, CreatedAt = excluded.CreatedAt, ThemePresetName = excluded.ThemePresetName;
            """;

        const string deleteItems = "DELETE FROM ServiceItems WHERE ServiceId = @ServiceId;";
        const string insertItem = """
            INSERT INTO ServiceItems (Id, ServiceId, SortOrder, ItemType, Title, Content, Notes, ThemePresetName, FilePath, ReferenceId)
            VALUES (@Id, @ServiceId, @SortOrder, @ItemType, @Title, @Content, @Notes, @ThemePresetName, @FilePath, @ReferenceId);
            """;

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(upsertService, service, transaction, cancellationToken: cancellationToken));
        await connection.ExecuteAsync(new CommandDefinition(deleteItems, new { ServiceId = service.Id }, transaction, cancellationToken: cancellationToken));

        foreach (var item in service.Items)
        {
            var normalizedItem = new
            {
                item.Id,
                ServiceId = service.Id,
                item.SortOrder,
                item.ItemType,
                item.Title,
                item.Content,
                item.Notes,
                item.ThemePresetName,
                item.FilePath,
                item.ReferenceId
            };

            await connection.ExecuteAsync(new CommandDefinition(insertItem, normalizedItem, transaction, cancellationToken: cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM Services WHERE Id = @id;", new { id }, cancellationToken: cancellationToken));
    }

    private async Task<IReadOnlyList<Service>> LoadServicesAsync(string sql, object? parameters, CancellationToken cancellationToken)
    {
        const string itemsSql = """
            SELECT Id, ServiceId, SortOrder, ItemType, Title, Content, Notes, ThemePresetName, FilePath, ReferenceId
            FROM ServiceItems
            WHERE ServiceId IN @Ids
            ORDER BY SortOrder;
            """;

        await using var connection = connectionFactory.Create();
        await connection.OpenAsync(cancellationToken);
        var services = (await connection.QueryAsync<Service>(new CommandDefinition(sql, parameters, cancellationToken: cancellationToken))).ToList();
        if (services.Count == 0)
        {
            return services;
        }

        var items = (await connection.QueryAsync<ServiceItem>(new CommandDefinition(itemsSql, new { Ids = services.Select(service => service.Id).ToArray() }, cancellationToken: cancellationToken)))
            .GroupBy(item => item.ServiceId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<ServiceItem>)group.OrderBy(item => item.SortOrder).ToList());

        foreach (var service in services)
        {
            service.Items = items.GetValueOrDefault(service.Id, Array.Empty<ServiceItem>());
        }

        return services;
    }
}
