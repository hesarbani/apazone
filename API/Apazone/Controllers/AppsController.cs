using Apazone.Application.Abstractions;
using Apazone.Api.Services;
using System.ComponentModel.DataAnnotations;
using Apazone.Domain.Apps;
using Apazone.Application.Features;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Apazone.Api.Controllers;
[ApiController, Authorize, Route("api/v1/developer/publishers/{publisherId:guid}/apps")]
public sealed class AppsController(ISender sender) : ControllerBase
{
    public sealed record CreateBody(AppPlatform Platform, [Required, MaxLength(200)] string Identity, [Required, MaxLength(100)] string Title, [Required(AllowEmptyStrings = true), MaxLength(160)] string Summary, [Required, MaxLength(80)] string Category);
    public sealed record EditBody([Required, MaxLength(100)] string Title, [Required(AllowEmptyStrings = true), MaxLength(160)] string Summary, [Required(AllowEmptyStrings = true), MaxLength(10000)] string Description, [Required, MaxLength(80)] string Category);
    [HttpGet, ProducesResponseType(typeof(Page<AppDto>), 200)] public async Task<IActionResult> List(Guid publisherId, CancellationToken ct, string? search = null, int page = 1, int pageSize = 20) => Ok(await sender.Send(new ListApps(publisherId, search, page, pageSize), ct));
    [HttpGet("{id:guid}"), ProducesResponseType(typeof(AppDto), 200)] public async Task<IActionResult> Get(Guid publisherId, Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetApp(publisherId, id), ct); Response.Headers.ETag = $"\"{result.Version}\""; return Ok(result);
    }
    [HttpPost, RequireCsrf, ProducesResponseType(typeof(AppDto), 201)] public async Task<IActionResult> Create(Guid publisherId, CreateBody body, CancellationToken ct)
    {
        var result = await sender.Send(new CreateApp(publisherId, body.Platform, body.Identity, body.Title, body.Summary, body.Category), ct);
        return Created($"/api/v1/developer/publishers/{publisherId}/apps/{result.Id}", result);
    }
    [HttpPatch("{id:guid}"), RequireCsrf, ProducesResponseType(typeof(AppDto), 200)] public async Task<IActionResult> Edit(Guid publisherId, Guid id, EditBody body, CancellationToken ct)
    {
        if (!Request.Headers.TryGetValue("If-Match", out var version) || string.IsNullOrWhiteSpace(version)) return StatusCode(428, new { code = "version_required", message = "هدر If-Match لازم است." });
        var result = await sender.Send(new EditApp(publisherId, id, version.ToString().Trim('"'), body.Title, body.Summary, body.Description, body.Category), ct);
        Response.Headers.ETag = $"\"{result.Version}\""; return Ok(result);
    }
}
[ApiController, Route("api/v1/catalog")]
public sealed class CatalogController(ISender sender) : ControllerBase
{
    [HttpGet, ProducesResponseType(typeof(Page<AppDto>), 200)] public async Task<IActionResult> List(CancellationToken ct, string? search = null, int page = 1, int pageSize = 20) => Ok(await sender.Send(new GetCatalog(search, page, pageSize), ct));
}