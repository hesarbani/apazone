using System.ComponentModel.DataAnnotations;
using Apazone.Api.Admin;
using Apazone.Api.Services;
using Apazone.Application.Abstractions;
using Apazone.Application.Admin;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Apazone.Api.Controllers;
[ApiController,Route("api/v1/admin"),Authorize(Policy=AdminSchemes.Policy),EnableRateLimiting("admin")]
public sealed class AdminController(ISender sender) : ControllerBase
{
 public sealed record CreateBody([Required,MinLength(3),MaxLength(100)]string Username,[Required,EmailAddress,MaxLength(254)]string Email,[Required,MinLength(12),MaxLength(128)]string Password,[Required,MinLength(5),MaxLength(1000)]string Reason);
 public sealed record StatusBody(bool Disabled,[Required,MinLength(5),MaxLength(1000)]string Reason);
 public sealed record RolesBody([Required,MaxLength(4)]string[] Roles,[Required,MinLength(5),MaxLength(1000)]string Reason);
 public sealed record ReasonBody([Required,MinLength(5),MaxLength(1000)]string Reason);
 private string Key()=>Request.Headers["Idempotency-Key"].ToString();
 private string Version(){var value=Request.Headers.IfMatch.ToString().Trim('"');if(string.IsNullOrEmpty(value))throw new AppException("version_required","هدر If-Match برای این عملیات لازم است.",428);return value;}
 [HttpGet("dashboard"),ProducesResponseType(typeof(AdminDashboardDto),200)]public async Task<IActionResult> Dashboard(CancellationToken ct)=>Ok(await sender.Send(new AdminDashboard(),ct));
 [HttpGet("users"),ProducesResponseType(typeof(Page<AdminUserDto>),200)]public async Task<IActionResult> Users(CancellationToken ct,string? search=null,bool? disabled=null,string? role=null,int page=1,int pageSize=20)=>Ok(await sender.Send(new AdminUsers(search,disabled,role,page,pageSize),ct));
 [HttpGet("users/{id:guid}"),ProducesResponseType(typeof(AdminUserDetailDto),200)]public async Task<IActionResult> UserDetail(Guid id,CancellationToken ct){var result=await sender.Send(new AdminUser(id),ct);Response.Headers.ETag=$"\"{result.User.Version}\"";return Ok(result);}
 [HttpPost("users"),RequireCsrf,ProducesResponseType(typeof(AdminUserDto),201)]public async Task<IActionResult> Create(CreateBody b,CancellationToken ct){var r=await sender.Send(new AdminCreateUser(b.Username,b.Email,b.Password,b.Reason,Key()),ct);return Created($"/api/v1/admin/users/{r.Id}",r);}
 [HttpPatch("users/{id:guid}/status"),RequireCsrf,ProducesResponseType(typeof(AdminUserDto),200)]public async Task<IActionResult> Status(Guid id,StatusBody b,CancellationToken ct)=>Ok(await sender.Send(new AdminChangeUser(id,b.Disabled,Version(),b.Reason,Key()),ct));
 [HttpPut("users/{id:guid}/roles"),RequireCsrf,ProducesResponseType(typeof(AdminUserDto),200)]public async Task<IActionResult> Roles(Guid id,RolesBody b,CancellationToken ct)=>Ok(await sender.Send(new AdminChangeRoles(id,b.Roles,Version(),b.Reason,Key()),ct));
 [HttpPost("users/{id:guid}/revoke-sessions"),RequireCsrf,ProducesResponseType(typeof(AdminUserDto),200)]public async Task<IActionResult> Revoke(Guid id,ReasonBody b,CancellationToken ct)=>Ok(await sender.Send(new AdminRevokeSessions(id,Version(),b.Reason,Key()),ct));
 [HttpPost("users/{id:guid}/unlock"),RequireCsrf,ProducesResponseType(typeof(AdminUserDto),200)]public async Task<IActionResult> Unlock(Guid id,ReasonBody b,CancellationToken ct)=>Ok(await sender.Send(new AdminUnlock(id,Version(),b.Reason,Key()),ct));
 [HttpGet("publishers"),ProducesResponseType(typeof(Page<AdminPublisherDto>),200)]public async Task<IActionResult> Publishers(CancellationToken ct,string? search=null,int page=1,int pageSize=20)=>Ok(await sender.Send(new AdminPublishers(search,page,pageSize),ct));
 [HttpGet("apps"),ProducesResponseType(typeof(Page<AdminAppDto>),200)]public async Task<IActionResult> Apps(CancellationToken ct,string? search=null,int page=1,int pageSize=20)=>Ok(await sender.Send(new AdminApps(search,page,pageSize),ct));
 [HttpGet("audit"),ProducesResponseType(typeof(Page<AdminAuditDto>),200)]public async Task<IActionResult> Audit(CancellationToken ct,string? action=null,Guid? actor=null,int page=1,int pageSize=20)=>Ok(await sender.Send(new AdminAudit(action,actor,page,pageSize),ct));
}