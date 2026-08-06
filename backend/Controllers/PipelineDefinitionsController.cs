using System.Text;
using MappingStudio.Api.Models;
using MappingStudio.Api.Services;
using MappingStudio.Api.Pipelines.FileMapping;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;

namespace MappingStudio.Api.Controllers;

[ApiController]
[Route("api/pipeline-definitions")]
public sealed class PipelineDefinitionsController : ControllerBase
{
    private const long MaximumFileSize = 10 * 1024 * 1024;
    private readonly IPipelineDefinitionService _service;
    private readonly IDynamicPipelineRunner _runner;
    private readonly IPipelineRunRepository _runRepository;
    private readonly FtpGetterAdapter _ftpGetter;
    private readonly IPipelineInputDecoder _inputDecoder;

    public PipelineDefinitionsController(
        IPipelineDefinitionService service,
        IDynamicPipelineRunner runner,
        IPipelineRunRepository runRepository,
        FtpGetterAdapter ftpGetter,
        IPipelineInputDecoder inputDecoder)
    {
        _service = service;
        _runner = runner;
        _runRepository = runRepository;
        _ftpGetter = ftpGetter;
        _inputDecoder = inputDecoder;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] bool activeOnly,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetAllAsync(activeOnly, cancellationToken));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(
        string id,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetAsync(id, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public Task<IActionResult> Create(
        [FromBody] SavePipelineDefinitionRequest request,
        CancellationToken cancellationToken) =>
        Save(null, request, cancellationToken);

    [HttpPut("{id}")]
    public Task<IActionResult> Update(
        string id,
        [FromBody] SavePipelineDefinitionRequest request,
        CancellationToken cancellationToken) =>
        Save(id, request, cancellationToken);

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(
        string id,
        CancellationToken cancellationToken) =>
        await _service.DeleteAsync(id, cancellationToken)
            ? NoContent()
            : NotFound();

    [HttpGet("{id}/runs")]
    public async Task<IActionResult> GetRuns(
        string id,
        CancellationToken cancellationToken)
    {
        var runs = await _runRepository.GetByPipelineAsync(
            id,
            cancellationToken);
        return Ok(runs.Select(run => new
        {
            run.Id,
            run.RunId,
            run.PipelineId,
            run.PipelineName,
            run.FileName,
            run.ActorRole,
            run.Status,
            run.Steps,
            OutputJson = run.OutputJson is null
                ? null
                : BsonTypeMapper.MapToDotNetValue(run.OutputJson),
            run.StartedAt,
            run.CompletedAt
        }));
    }

    [HttpGet("ftp-files")]
    public async Task<IActionResult> GetFtpFiles(
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _ftpGetter.GetAvailableFilesAsync(
                cancellationToken));
        }
        catch (Exception exception) when (
            exception is not OperationCanceledException)
        {
            return Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "FTP dosyaları alınamadı.",
                detail: exception.Message);
        }
    }

    [HttpPost("{id}/run")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Run(
        string id,
        IFormFile? file,
        [FromForm] string? runId,
        [FromForm] string? actorRole,
        [FromForm] string? sourceType,
        [FromForm] string? ftpPath,
        [FromForm] bool saveOutputToFtp,
        CancellationToken cancellationToken)
    {
        bool useFtp = string.Equals(
            sourceType,
            "ftp",
            StringComparison.OrdinalIgnoreCase);

        if (!useFtp
            && (file is null
                || file.Length == 0
                || file.Length > MaximumFileSize))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Dosya geçersiz.",
                Detail = "Boş olmayan ve en fazla 10 MB bir dosya yükleyin."
            });
        }

        if (useFtp && string.IsNullOrWhiteSpace(ftpPath))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "FTP dosya yolu gerekli.",
                Detail = "Örneğin /input.json biçiminde bir yol girin."
            });
        }

        var definition = await _service.GetAsync(id, cancellationToken);
        if (definition is null || definition.Status != "active")
        {
            return NotFound(new ProblemDetails
            {
                Title = "Aktif pipeline bulunamadı."
            });
        }

        string rawData;
        string fileName;

        if (useFtp)
        {
            PipelineInput ftpInput = await _ftpGetter.GetDataAsync(
                ftpPath!,
                cancellationToken);
            DecodedPipelineInput decoded =
                _inputDecoder.Decode(ftpInput);
            rawData = decoded.RawData;
            fileName = ftpInput.FileName;
        }
        else
        {
            using var buffer = new MemoryStream();
            await file!.CopyToAsync(buffer, cancellationToken);
            var uploadedInput = new PipelineInput(
                Path.GetFileName(file.FileName),
                string.IsNullOrWhiteSpace(file.ContentType)
                    ? PipelineInputMetadata.GetContentType(file.FileName)
                    : file.ContentType,
                buffer.ToArray());
            DecodedPipelineInput decoded =
                _inputDecoder.Decode(uploadedInput);
            rawData = decoded.RawData;
            fileName = uploadedInput.FileName;
        }

        var result = await _runner.RunAsync(
            definition,
            string.IsNullOrWhiteSpace(runId)
                ? Guid.NewGuid().ToString("N")
                : runId.Trim(),
            fileName,
            rawData,
            actorRole ?? "user",
            saveOutputToFtp,
            cancellationToken);
        return Ok(result);
    }

    private async Task<IActionResult> Save(
        string? id,
        SavePipelineDefinitionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.SaveAsync(id, request, cancellationToken));
        }
        catch (PipelineDefinitionValidationException exception)
        {
            return BadRequest(new
            {
                title = "Pipeline tanımı geçersiz.",
                errors = exception.Errors
            });
        }
    }
}
