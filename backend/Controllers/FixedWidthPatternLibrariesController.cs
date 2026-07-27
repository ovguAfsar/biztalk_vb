using MappingStudio.Api.Data;
using MappingStudio.Api.DTOs;
using MappingStudio.Api.Services;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace MappingStudio.Api.Controllers;

/// <summary>
/// Admin Library yönetim ekranının sabit genişlikli desen API'sidir.
/// </summary>
[ApiController]
[Route("api/fixed-width-pattern-libraries")]
public sealed class FixedWidthPatternLibrariesController : ControllerBase
{
    private readonly IFixedWidthPatternLibraryService _service;
    private readonly IFixedWidthPatternLibrarySeeder _seeder;

    public FixedWidthPatternLibrariesController(
        IFixedWidthPatternLibraryService service,
        IFixedWidthPatternLibrarySeeder seeder)
    {
        _service = service;
        _seeder = seeder;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var libraries = await _service.GetAllAsync(cancellationToken);
        return Ok(libraries);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(
        string id,
        CancellationToken cancellationToken)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return BadRequest(new
            {
                title = "Library ID geçersiz."
            });
        }

        var library = await _service.GetByIdAsync(id, cancellationToken);
        return library is null
            ? NotFound()
            : Ok(library);
    }

    [HttpPatch("{id}/deactivate")]
    public async Task<IActionResult> Deactivate(
        string id,
        CancellationToken cancellationToken)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return BadRequest(new
            {
                title = "Library ID geçersiz."
            });
        }

        var library = await _service.DeactivateAsync(
            id,
            cancellationToken);

        if (library is null)
        {
            return NotFound(new
            {
                title = "Aktif Library kaydı bulunamadı."
            });
        }

        return Ok(library);
    }

    [HttpPost("seed-defaults")]
    public async Task<IActionResult> SeedDefaults(
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _seeder.SeedDefaultsAsync(cancellationToken);
            return Ok(result);
        }
        catch (FixedWidthPatternLibraryValidationException exception)
        {
            return BadRequest(new
            {
                title = "Varsayılan Library tanımlarından biri geçersiz.",
                errors = exception.Errors
            });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateFixedWidthPatternLibraryRequest? request,
        CancellationToken cancellationToken)
    {
        try
        {
            var library = await _service.CreateAsync(
                request,
                cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = library.Id },
                library);
        }
        catch (FixedWidthPatternLibraryValidationException exception)
        {
            return BadRequest(new
            {
                title = "Library tanımı geçersiz.",
                errors = exception.Errors
            });
        }
        catch (MongoWriteException exception)
            when (exception.WriteError?.Category
                  == ServerErrorCategory.DuplicateKey)
        {
            return Conflict(new
            {
                title = "Library kaydı çakışıyor.",
                detail = "Aynı patternType ve variant için yalnızca bir "
                    + "aktif sürüm bulunabilir ve aynı sürüm numarası "
                    + "ikinci kez kullanılamaz."
            });
        }
    }
}
