namespace MappingStudio.Api.Pipelines.FileMapping;

public interface IGetterAdapter
{
    Task<PipelineInput> GetDataAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<PipelineInput>> GetFilesAsync(
        CancellationToken cancellationToken);
}
