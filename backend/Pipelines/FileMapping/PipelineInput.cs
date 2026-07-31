namespace MappingStudio.Api.Pipelines.FileMapping;

public sealed record PipelineInput(
    string FileName,
    string? ContentType,
    byte[] Content);
