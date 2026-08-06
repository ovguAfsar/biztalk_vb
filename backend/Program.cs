using MappingStudio.Api.Data;
using MappingStudio.Api.Pipelines.FixedWidth;
using MappingStudio.Api.Pipelines.FileMapping;
using MappingStudio.Api.Options;
using MappingStudio.Api.Repositories;
using MappingStudio.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MappingStudio.Api.Hubs;
using MappingStudio.Api.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services
    .AddOptions<MongoDbOptions>()
    .Bind(builder.Configuration.GetSection(MongoDbOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddOptions<OllamaOptions>()
    .Bind(builder.Configuration.GetSection(OllamaOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddOptions<FilePipelineOptions>()
    .Bind(builder.Configuration.GetSection(FilePipelineOptions.SectionName))
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.InputFilePath),
        "FilePipeline:InputFilePath is required.")
      .Validate(
          options => !string.IsNullOrWhiteSpace(options.OutputFilePath),
          "FilePipeline:OutputFilePath is required.")
      .ValidateOnStart();

builder.Services
    .AddOptions<FtpOptions>()
    .Bind(builder.Configuration.GetSection(FtpOptions.SectionName))
    .ValidateDataAnnotations();
       
builder.Services.AddSingleton<IMongoClient>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<MongoDbOptions>>().Value;
    return new MongoClient(options.ConnectionString);
});

builder.Services.AddScoped<IMongoDatabase>(serviceProvider =>
{
    var options = serviceProvider.GetRequiredService<IOptions<MongoDbOptions>>().Value;
    var client = serviceProvider.GetRequiredService<IMongoClient>();
    return client.GetDatabase(options.DatabaseName);
});

builder.Services.AddScoped<IMappingRepository, MappingRepository>();
builder.Services.AddScoped<IMappingService, MappingService>();
builder.Services.AddScoped<IMappingOutputRepository, MappingOutputRepository>();
builder.Services.AddScoped<IMappingOutputService, MappingOutputService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPasswordHasher<UserDocument>, PasswordHasher<UserDocument>>();
builder.Services.AddScoped<
    IFixedWidthPatternLibraryRepository,
    FixedWidthPatternLibraryRepository>();
builder.Services.AddScoped<
    IFixedWidthPatternLibraryService,
    FixedWidthPatternLibraryService>();
builder.Services.AddScoped<
    IFixedWidthPatternLibrarySeeder,
    FixedWidthPatternLibrarySeeder>();
builder.Services.AddSingleton<
    IFixedWidthPatternLibraryValidator,
    FixedWidthPatternLibraryValidator>();
builder.Services.AddSingleton<IFixedWidthParser, FixedWidthParser>();
builder.Services.AddScoped<
    IFixedWidthPatternDetector,
    FixedWidthPatternDetector>();
builder.Services.AddSingleton<
    IPipelineStatusNotifier,
    SignalRPipelineStatusNotifier>();
builder.Services.AddScoped<
    IPipelineDefinitionService,
    PipelineDefinitionService>();
builder.Services.AddScoped<IDynamicPipelineRunner, DynamicPipelineRunner>();
builder.Services.AddScoped<IPipelineRunRepository, PipelineRunRepository>();

string getterType = builder.Configuration[
    $"{FilePipelineOptions.SectionName}:GetterType"] ?? "File";

builder.Services.AddScoped<FileGetterAdapter>();
builder.Services.AddScoped<FtpGetterAdapter>();
builder.Services.AddScoped<FtpSenderAdapter>();

if (getterType.Equals("Ftp", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IGetterAdapter>(serviceProvider =>
        serviceProvider.GetRequiredService<FtpGetterAdapter>());
}
else if (getterType.Equals("File", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IGetterAdapter>(serviceProvider =>
        serviceProvider.GetRequiredService<FileGetterAdapter>());
}
else
{
    throw new InvalidOperationException(
        $"Unsupported FilePipeline getter type: '{getterType}'.");
}

builder.Services.AddScoped<IRawDataConverter, RawDataJsonConverter>();
builder.Services.AddSingleton<Utf8PipelineInputDecoder>();
builder.Services.AddSingleton<XlsxPipelineInputDecoder>();
builder.Services.AddSingleton<
    IPipelineInputDecoder,
    PipelineInputDecoder>();
builder.Services.AddScoped<IInputValidator, JsonInputValidator>();
builder.Services.AddScoped<ISenderAdapter, FileSenderAdapter>();
builder.Services.AddScoped<IFileMappingPipeline, FileMappingPipeline>();

builder.Services.AddHttpClient<IOllamaMappingSuggestionService, OllamaMappingSuggestionService>((serviceProvider, httpClient) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<OllamaOptions>>().Value;
    httpClient.BaseAddress = new Uri(options.BaseUrl);
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();

            return;
        }

        policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
    await authService.SeedDefaultUsersAsync(CancellationToken.None);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.MapControllers();
app.MapHub<PipelineStatusHub>("/hubs/pipeline-status");

app.Run();
