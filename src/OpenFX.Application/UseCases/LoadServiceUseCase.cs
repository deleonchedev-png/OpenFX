using OpenFX.Application.Services;
using OpenFX.Core.Entities;
using OpenFX.Core.Repositories;

namespace OpenFX.Application.UseCases;

public sealed class LoadServiceUseCase(IServiceRepository serviceRepository, IMediaService mediaService)
{
    public async Task<Service?> ExecuteAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
        {
            return null;
        }

        foreach (var item in service.Items.Where(item => !string.IsNullOrWhiteSpace(item.FilePath)))
        {
            await mediaService.PreloadAsync(item.FilePath!, cancellationToken);
        }

        return service;
    }
}
