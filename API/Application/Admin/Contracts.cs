using Apazone.Application.Abstractions;
namespace Apazone.Application.Admin;
public static class AdminPermissions
{
    public const string Dashboard = "dashboard:read", UsersRead = "users:read", UsersWrite = "users:write", RolesWrite = "roles:write", PublishersRead = "publishers:read", AppsRead = "apps:read", AppsWrite = "apps:write", AuditRead = "audit:read";
    public static readonly string[] RoleNames = ["Admin", "UserAdmin", "Moderator", "Auditor"];
    public static string[] ForRoles(IEnumerable<string> roles) => roles.SelectMany(r => r switch {
        "Admin" => new[] { Dashboard, UsersRead, UsersWrite, RolesWrite, PublishersRead, AppsRead, AppsWrite, AuditRead },
        "UserAdmin" => new[] { Dashboard, UsersRead, UsersWrite },
        "Moderator" => new[] { Dashboard, PublishersRead, AppsRead },
        "Auditor" => new[] { Dashboard, AuditRead }, _ => Array.Empty<string>() }).Distinct().ToArray();
}
public interface IAdminSession
{
    Guid UserId { get; }
    string SecurityStamp { get; }
    bool Mfa { get; }
    bool DevelopmentPasswordOnly => false;
    DateTime AuthenticatedAt { get; }
    string TraceId { get; }
}
public interface IAdminAccess
{
    Task Demand(string permission, bool write, CancellationToken ct);
    Task<string[]> Permissions(CancellationToken ct);
}
public sealed record AdminUserDto(Guid Id, string Username, string? Email, bool EmailConfirmed, bool Disabled, bool MfaEnabled, DateTimeOffset? LockedUntil, string[] Roles, string Version);
public sealed record AdminMembershipDto(Guid PublisherId, string PublisherName, string Role);
public sealed record AdminUserDetailDto(AdminUserDto User, IReadOnlyList<AdminMembershipDto> Memberships);
public sealed record AdminDashboardDto(int Users, int DisabledUsers, int Staff, int Publishers, int Apps, int DraftApps, int PublishedApps, int PendingEvents);
public sealed record AdminPublisherDto(Guid Id, string Name, int Members, int Apps, DateTime CreatedAt);
public sealed record AdminAppDto(Guid Id, Guid PublisherId, string PublisherName, string Title, string Identity, string Platform, string State, DateTime UpdatedAt);
public sealed record AdminAuditDto(Guid Id, Guid ActorId, Guid? TargetId, string Action, string Reason, string Changes, string TraceId, DateTime CreatedAt);
public interface IAdminRepository
{
    Task<AdminDashboardDto> Dashboard(CancellationToken ct);
    Task<Page<AdminUserDto>> Users(string? search, bool? disabled, string? role, int page, int pageSize, CancellationToken ct);
    Task<AdminUserDetailDto> User(Guid id, CancellationToken ct);
    Task<AdminUserDto> CreateUser(string username, string email, string password, string reason, string key, CancellationToken ct);
    Task<AdminUserDto> ChangeUser(Guid id, bool disabled, string version, string reason, string key, CancellationToken ct);
    Task<AdminUserDto> ChangeRoles(Guid id, string[] roles, string version, string reason, string key, CancellationToken ct);
    Task<AdminUserDto> RevokeSessions(Guid id, string version, string reason, string key, CancellationToken ct);
    Task<AdminUserDto> Unlock(Guid id, string version, string reason, string key, CancellationToken ct);
    Task<Page<AdminPublisherDto>> Publishers(string? search, int page, int pageSize, CancellationToken ct);
    Task<Page<AdminAppDto>> Apps(string? search, int page, int pageSize, CancellationToken ct);
    Task<Page<AdminAuditDto>> Audit(string? action, Guid? actor, int page, int pageSize, CancellationToken ct);
}