using OpenFX.Core.Entities;

namespace OpenFX.Core.Repositories;

public interface IMediaAssetRepository
{
    Task<IReadOnlyList<MediaAsset>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MediaAsset>> GetByTypeAsync(MediaAssetType type, CancellationToken cancellationToken = default);
    Task UpsertAsync(MediaAsset asset, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
