using Microsoft.AspNetCore.SignalR;

namespace MappingStudio.Api.Hubs;

/// <summary>
/// Frontend'in belirli bir pipeline çalışmasını runId üzerinden
/// canlı olarak takip etmesini sağlar.
/// </summary>
public sealed class PipelineStatusHub : Hub
{
    public Task SubscribeToRun(string runId)
    {
        if (string.IsNullOrWhiteSpace(runId))
        {
            throw new HubException("runId zorunludur.");
        }

        if (runId.Trim().Length > 128)
        {
            throw new HubException(
                "runId 128 karakterden uzun olamaz.");
        }

        return Groups.AddToGroupAsync(
            Context.ConnectionId,
            runId.Trim());
    }

    public Task UnsubscribeFromRun(string runId)
    {
        if (string.IsNullOrWhiteSpace(runId))
        {
            throw new HubException("runId zorunludur.");
        }

        if (runId.Trim().Length > 128)
        {
            throw new HubException(
                "runId 128 karakterden uzun olamaz.");
        }

        return Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            runId.Trim());
    }
}
