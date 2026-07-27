namespace MappingStudio.Api.Hubs;

/// <summary>
/// Pipeline adımlarının durumlarını frontend'e gönderme sözleşmesidir.
/// </summary>
public interface IPipelineStatusNotifier
{
    Task NotifyAsync(
        PipelineStatusUpdate update,
        CancellationToken cancellationToken);
}