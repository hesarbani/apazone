using Apazone.Application.Abstractions;
using Apazone.Api.Services;
using System.ComponentModel.DataAnnotations;
using Apazone.Application.Features;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Apazone.Api.Controllers;
[ApiController, Authorize, Route("api/v1/developer/publishers")]
public sealed class PublishersController(ISender sender) : ControllerBase
{
    public sealed record CreateBody([Required, MinLength(2), MaxLength(120)] string Name);
    [HttpGet, ProducesResponseType(typeof(IReadOnlyList<PublisherDto>), 200)] public async Task<IActionResult> List(CancellationToken ct) => Ok(await sender.Send(new ListPublishers(), ct));
    [HttpPost, RequireCsrf, ProducesResponseType(typeof(PublisherDto), 201)] public async Task<IActionResult> Create(CreateBody body, CancellationToken ct)
    {
        var result = await sender.Send(new CreatePublisher(body.Name), ct);
        return Created($"/api/v1/developer/publishers/{result.Id}", result);
    }
    [HttpGet("{publisherId:guid}/dashboard"), ProducesResponseType(typeof(DashboardDto), 200)] public async Task<IActionResult> Dashboard(Guid publisherId, CancellationToken ct) => Ok(await sender.Send(new GetDashboard(publisherId), ct));
}