using Microsoft.AspNetCore.SignalR;

namespace MappingStudio.Api.Hubs;

/// <summary>
/// Pipeline durumlarını ilgili runId SignalR grubuna gönderir.
/// </summary>
public sealed class SignalRPipelineStatusNotifier
    : IPipelineStatusNotifier
{
    private readonly IHubContext<PipelineStatusHub> _hubContext;

    public SignalRPipelineStatusNotifier(
        IHubContext<PipelineStatusHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyAsync(
        PipelineStatusUpdate update,
        CancellationToken cancellationToken)
    {
        return _hubContext.Clients
            .Group(update.RunId)
            .SendAsync(
                "PipelineStatusChanged",
                update,
                cancellationToken);
    }
}