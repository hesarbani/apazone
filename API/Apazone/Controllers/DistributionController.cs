using System.ComponentModel.DataAnnotations;
using Apazone.Api.Admin;
using Apazone.Api.Services;
using Apazone.Application.Abstractions;
using Apazone.Application.Admin;
using Apazone.Application.Distribution;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Apazone.Api.Controllers;
[ApiController,Route("api/v1/admin/store"),Authorize(Policy=AdminSchemes.Policy),EnableRateLimiting("admin")]
public sealed class AdminStoreController(ISender sender,IArtifactStorage storage,IAdminSession session,IAdminAccess access,AdminAuthService auth):ControllerBase
{
 public sealed record PublishBody([Required]ExternalAppInput Input);
 public sealed record RevokeBody([Required,MinLength(5),MaxLength(1000)]string Reason);
 [HttpGet("apps/{id:guid}"),ProducesResponseType(typeof(StoreDetailDto),200)]
 public async Task<IActionResult> Details(Guid id,CancellationToken ct)=>Ok(await sender.Send(new AdminStoreDetails(id),ct));
 [HttpPost("apps"),RequireCsrf,ProducesResponseType(typeof(StoreDetailDto),201)]
 public async Task<IActionResult> Create(PublishBody body,CancellationToken ct){var result=await sender.Send(new PublishExternalApp(null,body.Input,null,Request.Headers["Idempotency-Key"].ToString()),ct);return Created($"/api/v1/catalog/{result.App.Id}",result);}
 [HttpPut("apps/{id:guid}"),RequireCsrf,ProducesResponseType(typeof(StoreDetailDto),200)]
 public async Task<IActionResult> Publish(Guid id,PublishBody body,CancellationToken ct)=>Ok(await sender.Send(new PublishExternalApp(id,body.Input,Request.Headers.IfMatch.ToString().Trim('"'),Request.Headers["Idempotency-Key"].ToString()),ct));
 [HttpPost("apps/{id:guid}/revoke"),RequireCsrf]
 public async Task<IActionResult> Revoke(Guid id,RevokeBody body,CancellationToken ct){await sender.Send(new RevokeStoreApp(id,Request.Headers.IfMatch.ToString().Trim('"'),body.Reason,Request.Headers["Idempotency-Key"].ToString()),ct);return NoContent();}
 [HttpPost("artifacts"),RequireCsrf,RequestSizeLimit(68157440),RequestFormLimits(MultipartBodyLengthLimit=68157440),ProducesResponseType(typeof(ArtifactDto),201)]
 public async Task<IActionResult> Upload(IFormFile file,[FromForm]bool demo,CancellationToken ct)
 {
  await access.Demand(AdminPermissions.AppsWrite,true,ct);if(file.Length==0)return UnprocessableEntity(new{code="invalid_file",message="فایل خالی است."});if(file.Length>64L*1024*1024)return StatusCode(413);
  await using var stream=file.OpenReadStream();var result=await storage.Upload(stream,file.FileName,demo,session.UserId,ct);await auth.Audit(session.UserId,"artifact.uploaded",result.Id.ToString(),ct);return Created($"/api/v1/admin/store/artifacts/{result.Id}",result);
 }
}
[ApiController,Route("api/v1/catalog"),AllowAnonymous]
public sealed class StoreDistributionController(ISender sender):ControllerBase
{
 [HttpGet("{id:guid}"),ProducesResponseType(typeof(StoreDetailDto),200)]
 public async Task<IActionResult> Details(Guid id,CancellationToken ct)=>Ok(await sender.Send(new StoreDetails(id),ct));
 [HttpGet("{id:guid}/download"),EnableRateLimiting("downloads")]
 public async Task<IActionResult> Download(Guid id,CancellationToken ct)
 {
  var target=await sender.Send(new DownloadApp(id),ct);Response.Headers.CacheControl="no-store";Response.Headers["X-Content-Type-Options"]="nosniff";
  if(target.ExternalUrl!=null)return Redirect(target.ExternalUrl);
  return new PhysicalFileResult(target.PhysicalPath!,target.ContentType){FileDownloadName=target.FileName,EnableRangeProcessing=true,EntityTag=new Microsoft.Net.Http.Headers.EntityTagHeaderValue("\""+target.Sha256+"\"")};
 }
}