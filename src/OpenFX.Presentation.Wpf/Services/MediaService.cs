using System.IO;
using System.Windows.Media.Imaging;
using OpenFX.Application.Services;

namespace OpenFX.Presentation.Wpf.Services;

public sealed class MediaService(ICacheService cacheService) : IMediaService
{
    public Task PreloadAsync(string path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return Task.CompletedTask;
        }

        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is ".jpg" or ".jpeg" or ".png")
        {
            var cacheKey = $"image:{path}";
            if (!cacheService.TryGetValue<BitmapImage>(cacheKey, out _))
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(path);
                image.EndInit();
                image.Freeze();
                cacheService.Set(cacheKey, image, TimeSpan.FromMinutes(20));
            }
        }

        return Task.CompletedTask;
    }
}
