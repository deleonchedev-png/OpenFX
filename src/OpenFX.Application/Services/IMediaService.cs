namespace OpenFX.Application.Services;

public interface IMediaService
{
    Task PreloadAsync(string path, CancellationToken cancellationToken = default);
}
