using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MappingStudio.Api.Models;

public sealed class PipelineDefinitionDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public required string Status { get; init; }

    public required List<PipelineStepDocument> Steps { get; init; }

    public required DateTime CreatedAt { get; init; }

    public required DateTime UpdatedAt { get; init; }
}

[BsonIgnoreExtraElements]
public sealed class PipelineStepDocument
{
    public required string Id { get; init; }

    public required string Type { get; init; }

    public required string Name { get; init; }

    public Dictionary<string, string> Settings { get; init; } = [];
}

public sealed class SavePipelineDefinitionRequest
{
    public required string Name { get; init; }

    public string? Description { get; init; }

    public string Status { get; init; } = "draft";

    public required List<PipelineStepDocument> Steps { get; init; }
}

public sealed class PipelineRunResult
{
    public required string RunId { get; init; }

    public required string PipelineId { get; init; }

    public required string FileName { get; init; }

    public required IReadOnlyList<PipelineRunStepResult> Steps { get; init; }

    public object? Output { get; init; }
}

public sealed class PipelineRunStepResult
{
    public required string StepId { get; init; }

    public required string Type { get; init; }

    public required string Name { get; init; }

    public required string Status { get; init; }

    public string? Message { get; init; }

    public IReadOnlyDictionary<string, string> Details { get; init; }
        = new Dictionary<string, string>();
}

public sealed class PipelineRunDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public required string Id { get; init; }

    public required string RunId { get; init; }

    [BsonRepresentation(BsonType.ObjectId)]
    public required string PipelineId { get; init; }

    public required string PipelineName { get; init; }

    public required string FileName { get; init; }

    public required string ActorRole { get; init; }

    public required string Status { get; init; }

    public required List<PipelineRunStepResult> Steps { get; init; }

    // BsonValue keeps arrays and objects queryable/expandable in MongoDB instead
    // of storing the generated JSON as one escaped string.
    public BsonValue? OutputJson { get; init; }

    public required DateTime StartedAt { get; init; }

    public required DateTime CompletedAt { get; init; }
}
