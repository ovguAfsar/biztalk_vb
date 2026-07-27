namespace MappingStudio.Api.Hubs;

/// <summary>
/// Pipeline'ın tek bir adımındaki güncel durumu frontend'e taşır.
/// </summary>
public sealed class PipelineStatusUpdate
{
    public required string RunId { get; init; }

    public required string FileName { get; init; }

    public required string Stage { get; init; }

    public required string Status { get; init; }

    public string? Message { get; init; }

    public string? SourceField { get; init; }

    public string? TargetField { get; init; }

    public string? TransformType { get; init; }

    public int? Sequence { get; init; }

    public int? TotalConnections { get; init; }

    public required DateTime Timestamp { get; init; }
}
