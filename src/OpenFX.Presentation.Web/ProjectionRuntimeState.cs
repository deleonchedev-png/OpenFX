using OpenFX.Application.Models;

namespace OpenFX.Presentation.Web;

public sealed class ProjectionRuntimeState
{
    private readonly object _sync = new();

    public ProjectionContent Preview { get; private set; } = ProjectionContent.Empty;
    public ProjectionContent Live { get; private set; } = ProjectionContent.Empty;

    public void SetPreview(ProjectionContent content)
    {
        lock (_sync)
        {
            Preview = content;
        }
    }

    public void SetLive(ProjectionContent content)
    {
        lock (_sync)
        {
            Live = content;
        }
    }

    public void Blackout()
    {
        lock (_sync)
        {
            Live = new ProjectionContent
            {
                Kind = ProjectionContentKind.Blackout,
                Title = string.Empty,
                Body = string.Empty
            };
        }
    }
}
