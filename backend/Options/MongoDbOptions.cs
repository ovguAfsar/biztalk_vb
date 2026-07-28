using System.ComponentModel.DataAnnotations;

namespace MappingStudio.Api.Options;

public sealed class MongoDbOptions
{
    public const string SectionName = "MongoDb";

    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Required]
    public string DatabaseName { get; init; } = string.Empty;

    [Required]
    public string MappingsCollectionName { get; init; } = "mappings";

    [Required]
    public string MappingOutputsCollectionName { get; init; } = "mapping_outputs";

    [Required]
    public string UsersCollectionName { get; init; } = "users";

    // Sabit genişlikli desen tanımlarının tutulacağı MongoDB collection adıdır.
    [Required]
    public string FixedWidthPatternLibrariesCollectionName { get; init; }
        = "fixed_width_pattern_libraries";

    [Required]
    public string PipelineDefinitionsCollectionName { get; init; }
        = "pipeline_definitions";

    [Required]
    public string PipelineRunsCollectionName { get; init; }
        = "pipeline_runs";
}
