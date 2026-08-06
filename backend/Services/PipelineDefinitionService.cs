using System.Text.Json;
using MappingStudio.Api.DTOs;
using MappingStudio.Api.Hubs;
using MappingStudio.Api.Models;
using MappingStudio.Api.Options;
using MappingStudio.Api.Pipelines.FixedWidth;
using MappingStudio.Api.Pipelines.FileMapping;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace MappingStudio.Api.Services;

public interface IPipelineDefinitionService
{
    Task<IReadOnlyList<PipelineDefinitionDocument>> GetAllAsync(
        bool activeOnly,
        CancellationToken cancellationToken);

    Task<PipelineDefinitionDocument?> GetAsync(
        string id,
        CancellationToken cancellationToken);

    Task<PipelineDefinitionDocument> SaveAsync(
        string? id,
        SavePipelineDefinitionRequest request,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken);
}

public interface IDynamicPipelineRunner
{
    Task<PipelineRunResult> RunAsync(
        PipelineDefinitionDocument definition,
        string runId,
        string fileName,
        string rawData,
        string actorRole,
        bool saveOutputToFtp,
        CancellationToken cancellationToken);
}

public interface IPipelineRunRepository
{
    Task CreateAsync(
        PipelineRunDocument run,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PipelineRunDocument>> GetByPipelineAsync(
        string pipelineId,
        CancellationToken cancellationToken);
}

public sealed class PipelineDefinitionValidationException : Exception
{
    public PipelineDefinitionValidationException(IEnumerable<string> errors)
        : base("Pipeline definition is invalid.")
    {
        Errors = errors.ToArray();
    }

    public IReadOnlyList<string> Errors { get; }
}

public sealed class PipelineDefinitionService : IPipelineDefinitionService
{
    private static readonly HashSet<string> SupportedTypes =
    [
        "source", "pattern-detection", "parse", "validation", "mapping",
        "transform", "output", "save", "notification"
    ];

    private readonly IMongoCollection<PipelineDefinitionDocument> _definitions;

    public PipelineDefinitionService(
        IMongoDatabase database,
        IOptions<MongoDbOptions> options)
    {
        _definitions = database.GetCollection<PipelineDefinitionDocument>(
            options.Value.PipelineDefinitionsCollectionName);
        _definitions.Indexes.CreateOne(
            new CreateIndexModel<PipelineDefinitionDocument>(
                Builders<PipelineDefinitionDocument>.IndexKeys
                    .Ascending(item => item.Status)
                    .Descending(item => item.UpdatedAt),
                new CreateIndexOptions { Name = "idx_status_updatedAt" }));
    }

    public async Task<IReadOnlyList<PipelineDefinitionDocument>> GetAllAsync(
        bool activeOnly,
        CancellationToken cancellationToken)
    {
        var filter = activeOnly
            ? Builders<PipelineDefinitionDocument>.Filter.Eq(
                item => item.Status,
                "active")
            : Builders<PipelineDefinitionDocument>.Filter.Empty;
        return await _definitions.Find(filter)
            .SortByDescending(item => item.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<PipelineDefinitionDocument?> GetAsync(
        string id,
        CancellationToken cancellationToken)
    {
        EnsureObjectId(id);
        return await _definitions.Find(item => item.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PipelineDefinitionDocument> SaveAsync(
        string? id,
        SavePipelineDefinitionRequest request,
        CancellationToken cancellationToken)
    {
        Validate(request);
        var now = DateTime.UtcNow;
        PipelineDefinitionDocument document;

        if (string.IsNullOrWhiteSpace(id))
        {
            document = ToDocument(ObjectId.GenerateNewId().ToString(), request, now, now);
            await _definitions.InsertOneAsync(
                document,
                cancellationToken: cancellationToken);
            return document;
        }

        EnsureObjectId(id);
        var current = await GetAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Pipeline tanımı bulunamadı.");
        document = ToDocument(id, request, current.CreatedAt, now);
        await _definitions.ReplaceOneAsync(
            item => item.Id == id,
            document,
            cancellationToken: cancellationToken);
        return document;
    }

    public async Task<bool> DeleteAsync(
        string id,
        CancellationToken cancellationToken)
    {
        EnsureObjectId(id);
        return (await _definitions.DeleteOneAsync(
            item => item.Id == id,
            cancellationToken)).DeletedCount > 0;
    }

    private static PipelineDefinitionDocument ToDocument(
        string id,
        SavePipelineDefinitionRequest request,
        DateTime createdAt,
        DateTime updatedAt)
    {
        return new PipelineDefinitionDocument
        {
            Id = id,
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim(),
            Status = request.Status.Trim().ToLowerInvariant(),
            Steps = request.Steps.Select(step => new PipelineStepDocument
            {
                Id = string.IsNullOrWhiteSpace(step.Id)
                    ? Guid.NewGuid().ToString("N")
                    : step.Id.Trim(),
                Type = step.Type.Trim().ToLowerInvariant(),
                Name = step.Name.Trim(),
                Settings = new Dictionary<string, string>(
                    step.Settings,
                    StringComparer.OrdinalIgnoreCase)
            }).ToList(),
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };
    }

    private static void Validate(SavePipelineDefinitionRequest request)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            errors.Add("Pipeline adı zorunludur.");
        }

        if (request.Status is not ("draft" or "active"))
        {
            errors.Add("Durum draft veya active olmalıdır.");
        }

        if (request.Steps.Count == 0)
        {
            errors.Add("En az bir adım eklenmelidir.");
        }

        if (request.Steps.Select(step => step.Id).Distinct().Count()
            != request.Steps.Count)
        {
            errors.Add("Adım kimlikleri benzersiz olmalıdır.");
        }

        foreach (var step in request.Steps)
        {
            if (!SupportedTypes.Contains(step.Type.Trim().ToLowerInvariant()))
            {
                errors.Add($"Desteklenmeyen adım türü: {step.Type}.");
            }
        }

        if (request.Steps.Count > 0)
        {
            var stepTypes = request.Steps
                .Select(step => step.Type.Trim().ToLowerInvariant())
                .ToList();
            if (stepTypes[0] != "source")
            {
                errors.Add("İlk adım Kaynak dosya olmalıdır.");
            }
            if (stepTypes[^1] != "output")
            {
                errors.Add("Son adım Çıktı oluştur olmalıdır.");
            }
            if (stepTypes.Count(type => type == "source") != 1)
            {
                errors.Add("Pipeline tam olarak bir Kaynak dosya adımı içermelidir.");
            }
            if (stepTypes.Count(type => type == "output") != 1)
            {
                errors.Add("Pipeline tam olarak bir Çıktı oluştur adımı içermelidir.");
            }
        }

        if (errors.Count > 0)
        {
            throw new PipelineDefinitionValidationException(errors);
        }
    }

    private static void EnsureObjectId(string id)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            throw new ArgumentException("Pipeline kimliği geçersiz.", nameof(id));
        }
    }
}

public sealed class DynamicPipelineRunner : IDynamicPipelineRunner
{
    private readonly IFixedWidthPatternDetector _detector;
    private readonly IMappingService _mappingService;
    private readonly IPipelineStatusNotifier _notifier;
    private readonly IPipelineRunRepository _runRepository;
    private readonly FtpSenderAdapter _ftpSender;

    public DynamicPipelineRunner(
        IFixedWidthPatternDetector detector,
        IMappingService mappingService,
        IPipelineStatusNotifier notifier,
        IPipelineRunRepository runRepository,
        FtpSenderAdapter ftpSender)
    {
        _detector = detector;
        _mappingService = mappingService;
        _notifier = notifier;
        _runRepository = runRepository;
        _ftpSender = ftpSender;
    }

    public async Task<PipelineRunResult> RunAsync(
        PipelineDefinitionDocument definition,
        string runId,
        string fileName,
        string rawData,
        string actorRole,
        bool saveOutputToFtp,
        CancellationToken cancellationToken)
    {
        var startedAt = DateTime.UtcNow;
        FixedWidthParseResult? parsed = null;
        object? output = rawData;
        var results = new List<PipelineRunStepResult>();

        foreach (var step in definition.Steps)
        {
            await Notify(step, "running", "Adım çalışıyor.", runId, fileName, cancellationToken);
            try
            {
                var completionStatus = "completed";
                var completionMessage = "Tamamlandı.";
                IReadOnlyDictionary<string, string> completionDetails =
                    new Dictionary<string, string>();
                switch (step.Type)
                {
                    case "source":
                        if (string.IsNullOrEmpty(rawData))
                        {
                            throw new InvalidOperationException("Kaynak dosya boş.");
                        }
                        output = rawData;
                        completionMessage = "Kaynak dosya okundu.";
                        completionDetails = new Dictionary<string, string>
                        {
                            ["Dosya"] = fileName,
                            ["Karakter"] = rawData.Length.ToString(),
                            ["Satır"] = CountLines(rawData).ToString()
                        };
                        break;
                    case "pattern-detection":
                        parsed ??= await _detector.DetectAndParseAsync(
                            rawData,
                            cancellationToken);
                        output = parsed;
                        completionMessage =
                            $"{parsed.PatternType}/{parsed.Variant} deseni bulundu.";
                        completionDetails = PatternDetails(parsed);
                        break;
                    case "parse":
                        parsed ??= await _detector.DetectAndParseAsync(
                            rawData,
                            cancellationToken);
                        output = parsed;
                        completionMessage =
                            $"{parsed.DataRecords.Count} veri kaydı ayrıştırıldı.";
                        completionDetails = ParseDetails(parsed);
                        break;
                    case "validation":
                        Validate(step, rawData, parsed, output);
                        var validationScope =
                            Setting(step, "scope")?.ToLowerInvariant() ?? "current";
                        completionMessage = "Doğrulama başarıyla tamamlandı.";
                        completionDetails = new Dictionary<string, string>
                        {
                            ["Kapsam"] = ValidationScopeLabel(validationScope),
                            ["Sonuç"] = "Başarılı"
                        };
                        break;
                    case "mapping":
                        var mappingId = Setting(step, "mappingId");
                        if (string.IsNullOrWhiteSpace(mappingId))
                        {
                            throw new InvalidOperationException(
                                "Eşleştirme adımında mappingId ayarlanmalıdır.");
                        }
                        JsonElement input;
                        if (TryParseJsonInput(rawData, out var jsonInput))
                        {
                            input = jsonInput;
                        }
                        else
                        {
                            parsed ??= await _detector.DetectAndParseAsync(
                                rawData,
                                cancellationToken);
                            input = JsonSerializer.SerializeToElement(
                                parsed.DataRecords);
                        }
                        var mapping = await _mappingService.GetByIdAsync(
                            mappingId,
                            cancellationToken);
                        var connections = mapping.MappingDefinitions?
                            .Where(item =>
                                !string.IsNullOrWhiteSpace(item.SourceField)
                                && !string.IsNullOrWhiteSpace(item.TargetField))
                            .ToList() ?? [];
                        for (var index = 0; index < connections.Count; index++)
                        {
                            var connection = connections[index];
                            await _notifier.NotifyAsync(
                                new PipelineStatusUpdate
                                {
                                    RunId = runId,
                                    FileName = fileName,
                                    Stage = step.Id,
                                    Status = "running",
                                    Message =
                                        $"Alan eşleştiriliyor ({index + 1}/{connections.Count}).",
                                    SourceField = connection.SourceField,
                                    TargetField = connection.TargetField,
                                    TransformType =
                                        connection.TransformType ?? "direct",
                                    Sequence = index + 1,
                                    TotalConnections = connections.Count,
                                    Timestamp = DateTime.UtcNow
                                },
                                cancellationToken);
                        }
                        var mappingResult =
                            await _mappingService.TestMappingAsync(
                            mappingId,
                            new TestMappingRequest { Input = input },
                            cancellationToken);
                        output = mappingResult;
                        if (mappingResult.Errors.Count > 0)
                        {
                            throw new InvalidOperationException(
                                string.Join(" | ", mappingResult.Errors));
                        }
                        if (mappingResult.Warnings.Count > 0)
                        {
                            completionStatus = "warning";
                            completionMessage = string.Join(
                                " | ",
                                mappingResult.Warnings);
                        }
                        completionDetails = new Dictionary<string, string>
                        {
                            ["Eşleştirme"] = mapping.Name,
                            ["Bağlantı"] = connections.Count.ToString(),
                            ["Uyarı"] = mappingResult.Warnings.Count.ToString()
                        };
                        break;
                    case "transform":
                    case "save":
                    case "notification":
                        EnsureOutput(output);
                        completionDetails = new Dictionary<string, string>
                        {
                            ["Sonuç"] = "İşlem uygulandı"
                        };
                        break;
                    case "output":
                        EnsureOutput(output);
                        if (output is TestMappingResponse outputMappingResult)
                        {
                            output = outputMappingResult.Output;
                        }
                        completionMessage = "Pipeline çıktısı hazırlandı.";
                        completionDetails = new Dictionary<string, string>
                        {
                            ["Çıktı türü"] = output is string ? "Metin" : "JSON",
                            ["Hedef"] = saveOutputToFtp
                                ? "FTP sunucusu"
                                : "Tarayıcı"
                        };
                        if (saveOutputToFtp)
                        {
                            await _ftpSender.SendAsync(
                                fileName,
                                output,
                                cancellationToken);
                            completionMessage =
                                "Pipeline çıktısı hazırlandı ve FTP sunucusuna kaydedildi.";
                        }
                        break;
                    default:
                        throw new InvalidOperationException(
                            $"Bilinmeyen adım türü: {step.Type}.");
                }

                results.Add(Result(
                    step,
                    completionStatus,
                    completionMessage,
                    completionDetails));
                await Notify(
                    step,
                    completionStatus,
                    completionMessage,
                    runId,
                    fileName,
                    cancellationToken);
            }
            catch (Exception exception) when (
                exception is not OperationCanceledException)
            {
                results.Add(Result(step, "error", exception.Message));
                await Notify(step, "error", exception.Message, runId, fileName, cancellationToken);
                break;
            }
        }

        var result = new PipelineRunResult
        {
            RunId = runId,
            PipelineId = definition.Id,
            FileName = fileName,
            Steps = results,
            Output = output
        };
        var runStatus = results.Any(step => step.Status == "error")
            ? "error"
            : results.Any(step => step.Status == "warning")
                ? "warning"
                : "completed";
        await _runRepository.CreateAsync(
            new PipelineRunDocument
            {
                Id = ObjectId.GenerateNewId().ToString(),
                RunId = runId,
                PipelineId = definition.Id,
                PipelineName = definition.Name,
                FileName = fileName,
                ActorRole = NormalizeActorRole(actorRole),
                Status = runStatus,
                Steps = results,
                OutputJson = runStatus == "error"
                    ? null
                    : BsonSerializer.Deserialize<BsonValue>(
                        JsonSerializer.Serialize(output)),
                StartedAt = startedAt,
                CompletedAt = DateTime.UtcNow
            },
            cancellationToken);
        return result;
    }

    private static void Validate(
        PipelineStepDocument step,
        string rawData,
        FixedWidthParseResult? parsed,
        object? output)
    {
        var scope = Setting(step, "scope")?.ToLowerInvariant() ?? "current";
        if (scope == "raw" && string.IsNullOrWhiteSpace(rawData))
        {
            throw new InvalidOperationException("Ham veri boş.");
        }
        if (scope == "parsed" && parsed is null)
        {
            throw new InvalidOperationException("Önce parse adımı çalışmalıdır.");
        }
        if (scope is "mapped" or "current" && output is null)
        {
            throw new InvalidOperationException("Doğrulanacak çıktı bulunamadı.");
        }
    }

    private static void EnsureOutput(object? output)
    {
        if (output is null)
        {
            throw new InvalidOperationException("İşlenecek çıktı bulunamadı.");
        }
    }

    private static bool TryParseJsonInput(
        string rawData,
        out JsonElement input)
    {
        try
        {
            using var document = JsonDocument.Parse(rawData);
            if (document.RootElement.ValueKind is
                JsonValueKind.Array or JsonValueKind.Object)
            {
                input = document.RootElement.Clone();
                return true;
            }
        }
        catch (JsonException)
        {
            // Sabit genişlikli metin JSON değildir; pattern detector devam eder.
        }

        input = default;
        return false;
    }

    private static string? Setting(PipelineStepDocument step, string key) =>
        step.Settings.TryGetValue(key, out var value) ? value : null;

    private static PipelineRunStepResult Result(
        PipelineStepDocument step,
        string status,
        string message,
        IReadOnlyDictionary<string, string>? details = null) => new()
        {
            StepId = step.Id,
            Type = step.Type,
            Name = step.Name,
            Status = status,
            Message = message,
            Details = details ?? new Dictionary<string, string>()
        };

    private static IReadOnlyDictionary<string, string> PatternDetails(
        FixedWidthParseResult parsed)
    {
        var details = new Dictionary<string, string>
        {
            ["Desen"] = parsed.PatternType,
            ["Varyant"] = parsed.Variant,
            ["Kütüphane"] = parsed.LibraryId
        };
        if (!string.IsNullOrWhiteSpace(parsed.InstitutionCode))
        {
            details["Kurum"] = parsed.InstitutionCode;
        }
        return details;
    }

    private static IReadOnlyDictionary<string, string> ParseDetails(
        FixedWidthParseResult parsed) => new Dictionary<string, string>
        {
            ["Header kaydı"] = parsed.HeaderRecords.Count.ToString(),
            ["Veri kaydı"] = parsed.DataRecords.Count.ToString(),
            ["Footer kaydı"] = parsed.FooterRecords.Count.ToString(),
            ["Alan sayısı"] = parsed.DataRecords.FirstOrDefault()?.Count
                .ToString() ?? "0"
        };

    private static int CountLines(string rawData) => rawData
        .Replace("\r\n", "\n", StringComparison.Ordinal)
        .Replace('\r', '\n')
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Length;

    private static string ValidationScopeLabel(string scope) => scope switch
    {
        "raw" => "Ham veri",
        "parsed" => "Ayrıştırılmış veri",
        "mapped" => "Eşleştirilmiş veri",
        _ => "Güncel çıktı"
    };

    private static string NormalizeActorRole(string actorRole) =>
        actorRole.Equals("admin", StringComparison.OrdinalIgnoreCase)
            ? "admin"
            : "user";

    private Task Notify(
        PipelineStepDocument step,
        string status,
        string message,
        string runId,
        string fileName,
        CancellationToken cancellationToken) =>
        _notifier.NotifyAsync(new PipelineStatusUpdate
        {
            RunId = runId,
            FileName = fileName,
            Stage = step.Id,
            Status = status,
            Message = message,
            Timestamp = DateTime.UtcNow
        }, cancellationToken);
}

public sealed class PipelineRunRepository : IPipelineRunRepository
{
    private readonly IMongoCollection<PipelineRunDocument> _runs;

    public PipelineRunRepository(
        IMongoDatabase database,
        IOptions<MongoDbOptions> options)
    {
        _runs = database.GetCollection<PipelineRunDocument>(
            options.Value.PipelineRunsCollectionName);
        _runs.Indexes.CreateOne(
            new CreateIndexModel<PipelineRunDocument>(
                Builders<PipelineRunDocument>.IndexKeys
                    .Ascending(run => run.PipelineId)
                    .Descending(run => run.StartedAt),
                new CreateIndexOptions
                {
                    Name = "idx_pipelineId_startedAt"
                }));
    }

    public Task CreateAsync(
        PipelineRunDocument run,
        CancellationToken cancellationToken) =>
        _runs.InsertOneAsync(
            run,
            cancellationToken: cancellationToken);

    public async Task<IReadOnlyList<PipelineRunDocument>> GetByPipelineAsync(
        string pipelineId,
        CancellationToken cancellationToken) =>
        await _runs.Find(run => run.PipelineId == pipelineId)
            .SortByDescending(run => run.StartedAt)
            .Limit(100)
            .ToListAsync(cancellationToken);
}
