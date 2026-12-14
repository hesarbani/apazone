using Apazone.Application.Admin;
using Apazone.Application.Abstractions;
using Apazone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace Apazone.Infrastructure.Admin;
public sealed class AdminAccess(ApazoneDbContext db,IAdminSession session) : IAdminAccess
{
 public async Task<string[]> Permissions(CancellationToken ct)
 {
    if(session.UserId==Guid.Empty || (!session.Mfa && !session.DevelopmentPasswordOnly)) return [];
    if(!await db.Users.AnyAsync(x=>x.Id==session.UserId && !x.IsDisabled && x.SecurityStamp==session.SecurityStamp,ct)) return [];
    var roles=await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId==session.UserId select r.Name!).ToListAsync(ct);
    return AdminPermissions.ForRoles(roles);
 }
 public async Task Demand(string permission,bool write,CancellationToken ct)
 {
    if(!(await Permissions(ct)).Contains(permission)) throw new AppException("admin_forbidden","اجازه این عملیات مدیریتی را ندارید.",403);
    if(write && (session.AuthenticatedAt>DateTime.UtcNow.AddSeconds(10) || DateTime.UtcNow-session.AuthenticatedAt>TimeSpan.FromMinutes(5))) throw new AppException("reauth_required","برای عملیات حساس، هویت خود را دوباره تأیید کنید.",428);
 }
}