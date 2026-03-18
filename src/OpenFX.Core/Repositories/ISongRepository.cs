using OpenFX.Core.Entities;

namespace OpenFX.Core.Repositories;

public interface ISongRepository
{
    Task<IReadOnlyList<Song>> SearchAsync(string query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Song>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Song?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task UpsertAsync(Song song, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
