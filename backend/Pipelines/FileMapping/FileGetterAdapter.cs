using MappingStudio.Api.Options;
using Microsoft.Extensions.Options;

namespace MappingStudio.Api.Pipelines.FileMapping;

public sealed class FileGetterAdapter : IGetterAdapter
{
    private readonly string _inputFilePath;

    public FileGetterAdapter(
        IOptions<FilePipelineOptions> options,
        IHostEnvironment environment)
    {
        _inputFilePath = Path.GetFullPath(
            options.Value.InputFilePath,
            environment.ContentRootPath);
    }

    public async Task<PipelineInput> GetDataAsync(
        CancellationToken cancellationToken)
    {
        if (!File.Exists(_inputFilePath))
        {
            throw new FileNotFoundException(
                "Pipeline input file was not found.",
                _inputFilePath);
        }
        var fileInfo = new FileInfo(_inputFilePath);
        PipelineInputMetadata.EnsureAllowedSize(
            fileInfo.Length,
            fileInfo.Name);

        byte[] content = await File.ReadAllBytesAsync(
            _inputFilePath,
            cancellationToken);

        return CreateInput(fileInfo.Name, content);
    }

    public async Task<IReadOnlyList<PipelineInput>> GetFilesAsync(
        CancellationToken cancellationToken)
    {
        string? inputDirectory = Path.GetDirectoryName(_inputFilePath);

        if (string.IsNullOrWhiteSpace(inputDirectory)
            || !Directory.Exists(inputDirectory))
        {
            throw new DirectoryNotFoundException(
                "Pipeline input directory was not found.");
        }

        string[] filePaths = Directory
            .EnumerateFiles(inputDirectory, "*", SearchOption.TopDirectoryOnly)
            .Where(PipelineInputMetadata.IsSupported)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var files = new List<PipelineInput>(filePaths.Length);

        foreach (string filePath in filePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var fileInfo = new FileInfo(filePath);
            PipelineInputMetadata.EnsureAllowedSize(
                fileInfo.Length,
                fileInfo.Name);

            byte[] content = await File.ReadAllBytesAsync(
                filePath,
                cancellationToken);

            files.Add(CreateInput(fileInfo.Name, content));
        }

        return files;
    }

    private static PipelineInput CreateInput(
        string fileName,
        byte[] content) =>
        new(
            fileName,
            PipelineInputMetadata.GetContentType(fileName),
            content);
}
