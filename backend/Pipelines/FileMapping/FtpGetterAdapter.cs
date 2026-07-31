using FluentFTP;
using MappingStudio.Api.Options;
using Microsoft.Extensions.Options;

namespace MappingStudio.Api.Pipelines.FileMapping;

public sealed class FtpGetterAdapter : IGetterAdapter
{
    private readonly FtpOptions _options;

    public FtpGetterAdapter(IOptions<FtpOptions> options)
    {
        _options = options.Value;
    }

    public async Task<PipelineInput> GetDataAsync(
        CancellationToken cancellationToken)
    {
        return await GetDataAsync(
            _options.RemotePath,
            cancellationToken);
    }

    public async Task<PipelineInput> GetDataAsync(
        string remotePath,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(remotePath))
        {
            throw new ArgumentException(
                "FTP dosya yolu bos olamaz.",
                nameof(remotePath));
        }

        using AsyncFtpClient client = CreateClient();
        await client.Connect(cancellationToken);

        return await ReadFileAsync(
            client,
            remotePath.Trim(),
            cancellationToken);
    }

    public async Task<IReadOnlyList<PipelineInput>> GetFilesAsync(
        CancellationToken cancellationToken)
    {
        using AsyncFtpClient client = CreateClient();
        await client.Connect(cancellationToken);

        FtpListItem[] listing = await client.GetListing(
            _options.RemoteDirectory,
            cancellationToken);

        var files = new List<PipelineInput>();

        foreach (FtpListItem item in listing
            .Where(item => item.Type == FtpObjectType.File)
            .Where(item => PipelineInputMetadata.IsSupported(item.Name))
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            PipelineInputMetadata.EnsureAllowedSize(
                item.Size,
                item.Name);

            PipelineInput input = await ReadFileAsync(
                client,
                item.FullName,
                cancellationToken);

            files.Add(input);
        }

        return files;
    }

    public async Task<IReadOnlyList<FtpRemoteFile>> GetAvailableFilesAsync(
        CancellationToken cancellationToken)
    {
        using AsyncFtpClient client = CreateClient();
        await client.Connect(cancellationToken);

        FtpListItem[] listing = await client.GetListing(
            _options.RemoteDirectory,
            cancellationToken);

        return listing
            .Where(item => item.Type == FtpObjectType.File)
            .Where(item => PipelineInputMetadata.IsSupported(item.Name))
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .Select(item => new FtpRemoteFile(item.Name, item.FullName))
            .ToArray();
    }

    private AsyncFtpClient CreateClient()
    {
        var client = new AsyncFtpClient(
            _options.Host,
            _options.Username,
            _options.Password,
            _options.Port);

        client.Config.EncryptionMode = _options.UseSsl
            ? FtpEncryptionMode.Explicit
            : FtpEncryptionMode.None;

        return client;
    }

    private static async Task<PipelineInput> ReadFileAsync(
        AsyncFtpClient client,
        string remotePath,
        CancellationToken cancellationToken)
    {
        await using Stream stream = await client.OpenRead(
            remotePath,
            FtpDataType.Binary,
            restart: 0,
            checkIfFileExists: true,
            cancellationToken);

        using var buffer = new MemoryStream();
        var chunk = new byte[81920];

        while (true)
        {
            int bytesRead = await stream.ReadAsync(
                chunk,
                cancellationToken);
            if (bytesRead == 0)
            {
                break;
            }

            PipelineInputMetadata.EnsureAllowedSize(
                buffer.Length + bytesRead,
                remotePath);
            await buffer.WriteAsync(
                chunk.AsMemory(0, bytesRead),
                cancellationToken);
        }

        string fileName = Path.GetFileName(remotePath) ?? "ftp-input";
        return new PipelineInput(
            fileName,
            PipelineInputMetadata.GetContentType(fileName),
            buffer.ToArray());
    }
}

public sealed record FtpRemoteFile(string Name, string Path);
