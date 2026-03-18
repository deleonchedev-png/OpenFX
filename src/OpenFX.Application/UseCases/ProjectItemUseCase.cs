using OpenFX.Application.Models;
using OpenFX.Application.Services;
using OpenFX.Core.Entities;

namespace OpenFX.Application.UseCases;

public sealed class ProjectItemUseCase(IProjectionService projectionService)
{
    public Task PreviewAsync(ServiceItem item) => projectionService.ShowPreviewAsync(ToProjectionContent(item));

    public Task ProjectAsync(ServiceItem item) => projectionService.ProjectAsync(ToProjectionContent(item));

    public static ProjectionContent ToProjectionContent(ServiceItem item)
    {
        return item.ItemType switch
        {
            ServiceItemType.Image => new ProjectionContent
            {
                Kind = ProjectionContentKind.Image,
                Title = item.Title,
                Body = item.Content,
                MediaPath = item.FilePath,
                SourceType = item.ItemType
            },
            ServiceItemType.Video => new ProjectionContent
            {
                Kind = ProjectionContentKind.Video,
                Title = item.Title,
                Body = item.Content,
                MediaPath = item.FilePath,
                SourceType = item.ItemType
            },
            _ => new ProjectionContent
            {
                Kind = ProjectionContentKind.Text,
                Title = item.Title,
                Body = item.Content,
                SourceType = item.ItemType
            }
        };
    }
}
