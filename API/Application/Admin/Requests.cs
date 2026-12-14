using Apazone.Application.Abstractions;
using MediatR;
namespace Apazone.Application.Admin;
public interface IAdminRequest { string Permission { get; } bool Write { get; } }
public sealed record AdminDashboard : IRequest<AdminDashboardDto>, IAdminRequest { public string Permission => AdminPermissions.Dashboard; public bool Write => false; }
public sealed record AdminUsers(string? Search, bool? Disabled, string? Role, int Page=1, int PageSize=20) : IRequest<Page<AdminUserDto>>, IAdminRequest { public string Permission => AdminPermissions.UsersRead; public bool Write => false; }
public sealed record AdminUser(Guid Id) : IRequest<AdminUserDetailDto>, IAdminRequest { public string Permission => AdminPermissions.UsersRead; public bool Write => false; }
public sealed record AdminCreateUser(string Username, string Email, string Password, string Reason, string Key) : IRequest<AdminUserDto>, IAdminRequest { public string Permission => AdminPermissions.UsersWrite; public bool Write => true; }
public sealed record AdminChangeUser(Guid Id, bool Disabled, string Version, string Reason, string Key) : IRequest<AdminUserDto>, IAdminRequest { public string Permission => AdminPermissions.UsersWrite; public bool Write => true; }
public sealed record AdminChangeRoles(Guid Id, string[] Roles, string Version, string Reason, string Key) : IRequest<AdminUserDto>, IAdminRequest { public string Permission => AdminPermissions.RolesWrite; public bool Write => true; }
public sealed record AdminRevokeSessions(Guid Id, string Version, string Reason, string Key) : IRequest<AdminUserDto>, IAdminRequest { public string Permission => AdminPermissions.UsersWrite; public bool Write => true; }
public sealed record AdminUnlock(Guid Id, string Version, string Reason, string Key) : IRequest<AdminUserDto>, IAdminRequest { public string Permission => AdminPermissions.UsersWrite; public bool Write => true; }
public sealed record AdminPublishers(string? Search,int Page=1,int PageSize=20) : IRequest<Page<AdminPublisherDto>>, IAdminRequest { public string Permission => AdminPermissions.PublishersRead; public bool Write => false; }
public sealed record AdminApps(string? Search,int Page=1,int PageSize=20) : IRequest<Page<AdminAppDto>>, IAdminRequest { public string Permission => AdminPermissions.AppsRead; public bool Write => false; }
public sealed record AdminAudit(string? Action,Guid? Actor,int Page=1,int PageSize=20) : IRequest<Page<AdminAuditDto>>, IAdminRequest { public string Permission => AdminPermissions.AuditRead; public bool Write => false; }
public sealed class AdminAuthorization<TRequest,TResponse>(IAdminAccess access) : IPipelineBehavior<TRequest,TResponse> where TRequest:notnull
{
    public async Task<TResponse> Handle(TRequest request,RequestHandlerDelegate<TResponse> next,CancellationToken ct) { if(request is IAdminRequest r) await access.Demand(r.Permission,r.Write,ct); return await next(); }
}
public sealed class AdminHandlers(IAdminRepository repository) :
 IRequestHandler<AdminDashboard,AdminDashboardDto>, IRequestHandler<AdminUsers,Page<AdminUserDto>>, IRequestHandler<AdminUser,AdminUserDetailDto>,
 IRequestHandler<AdminCreateUser,AdminUserDto>, IRequestHandler<AdminChangeUser,AdminUserDto>, IRequestHandler<AdminChangeRoles,AdminUserDto>, IRequestHandler<AdminRevokeSessions,AdminUserDto>, IRequestHandler<AdminUnlock,AdminUserDto>,
 IRequestHandler<AdminPublishers,Page<AdminPublisherDto>>, IRequestHandler<AdminApps,Page<AdminAppDto>>, IRequestHandler<AdminAudit,Page<AdminAuditDto>>
{
 public Task<AdminDashboardDto> Handle(AdminDashboard r,CancellationToken ct)=>repository.Dashboard(ct);
 public Task<Page<AdminUserDto>> Handle(AdminUsers r,CancellationToken ct)=>repository.Users(r.Search,r.Disabled,r.Role,r.Page,r.PageSize,ct);
 public Task<AdminUserDetailDto> Handle(AdminUser r,CancellationToken ct)=>repository.User(r.Id,ct);
 public Task<AdminUserDto> Handle(AdminCreateUser r,CancellationToken ct)=>repository.CreateUser(r.Username,r.Email,r.Password,r.Reason,r.Key,ct);
 public Task<AdminUserDto> Handle(AdminChangeUser r,CancellationToken ct)=>repository.ChangeUser(r.Id,r.Disabled,r.Version,r.Reason,r.Key,ct);
 public Task<AdminUserDto> Handle(AdminChangeRoles r,CancellationToken ct)=>repository.ChangeRoles(r.Id,r.Roles,r.Version,r.Reason,r.Key,ct);
 public Task<AdminUserDto> Handle(AdminRevokeSessions r,CancellationToken ct)=>repository.RevokeSessions(r.Id,r.Version,r.Reason,r.Key,ct);
 public Task<AdminUserDto> Handle(AdminUnlock r,CancellationToken ct)=>repository.Unlock(r.Id,r.Version,r.Reason,r.Key,ct);
 public Task<Page<AdminPublisherDto>> Handle(AdminPublishers r,CancellationToken ct)=>repository.Publishers(r.Search,r.Page,r.PageSize,ct);
 public Task<Page<AdminAppDto>> Handle(AdminApps r,CancellationToken ct)=>repository.Apps(r.Search,r.Page,r.PageSize,ct);
 public Task<Page<AdminAuditDto>> Handle(AdminAudit r,CancellationToken ct)=>repository.Audit(r.Action,r.Actor,r.Page,r.PageSize,ct);
}