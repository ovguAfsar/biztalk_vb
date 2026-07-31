namespace MappingStudio.Api.Pipelines.FileMapping;

public interface IPipelineInputDecoder
{
    DecodedPipelineInput Decode(PipelineInput input);
}

public enum PipelineInputFormat
{
    Json,
    Text,
    Xlsx
}

public sealed record DecodedPipelineInput(
    string FileName,
    PipelineInputFormat SourceFormat,
    string RawData);
