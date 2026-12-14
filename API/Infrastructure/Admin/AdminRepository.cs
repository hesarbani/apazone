using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Apazone.Application.Admin;
using Apazone.Application.Abstractions;
using Apazone.Domain.Apps;
using Apazone.Domain.Operations;
using Apazone.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace Apazone.Infrastructure.Admin;
public sealed class AdminRepository(ApazoneDbContext db,UserManager<ApazoneUser> users,IAdminSession session,IAdminAccess access) : IAdminRepository
{
 private static DateTime Utc(DateTime value)=>DateTime.SpecifyKind(value,DateTimeKind.Utc);
 private static void Filter(string? search,int page,int size){if(page<1 || page>100000 || size is <1 or >100 || search?.Length>100) throw new AppException("invalid_filter","فیلتر یا صفحه‌بندی نامعتبر است.",422);}
 private static AppException Missing()=>new("user_not_found","کاربر پیدا نشد.",404);
 private async Task<AdminUserDto> Map(ApazoneUser u,CancellationToken ct)=>new(u.Id,u.UserName??"",u.Email,u.EmailConfirmed,u.IsDisabled,u.TwoFactorEnabled,u.LockoutEnd,
    await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId==u.Id orderby r.Name select r.Name!).ToArrayAsync(ct),u.ConcurrencyStamp??"");
 public async Task<AdminDashboardDto> Dashboard(CancellationToken ct)=>new(await db.Users.CountAsync(ct),await db.Users.CountAsync(x=>x.IsDisabled,ct),await db.UserRoles.Select(x=>x.UserId).Distinct().CountAsync(ct),await db.Publishers.CountAsync(ct),await db.Apps.CountAsync(ct),await db.Apps.CountAsync(x=>x.State==AppState.Draft,ct),await db.Apps.CountAsync(x=>x.State==AppState.Published,ct),await db.Outbox.CountAsync(x=>x.ProcessedAt==null,ct));
 public async Task<Page<AdminUserDto>> Users(string? search,bool? disabled,string? role,int page,int pageSize,CancellationToken ct)
 {
    Filter(search,page,pageSize); var query=db.Users.AsNoTracking();
    if(!string.IsNullOrWhiteSpace(search)) query=query.Where(x=>x.UserName!.Contains(search) || (x.Email!=null && x.Email.Contains(search)));
    if(disabled.HasValue) query=query.Where(x=>x.IsDisabled==disabled);
    if(!string.IsNullOrWhiteSpace(role)) { if(!AdminPermissions.RoleNames.Contains(role)) throw new AppException("invalid_role","نقش نامعتبر است.",422); query=query.Where(x=>db.UserRoles.Any(ur=>ur.UserId==x.Id && db.Roles.Any(r=>r.Id==ur.RoleId && r.Name==role))); }
    var total=await query.CountAsync(ct); var items=await query.OrderBy(x=>x.UserName).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);
    var ids=items.Select(x=>x.Id).ToArray(); var roles=await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ids.Contains(ur.UserId) select new{ur.UserId,Name=r.Name!}).ToListAsync(ct);
    return new(items.Select(u=>new AdminUserDto(u.Id,u.UserName??"",u.Email,u.EmailConfirmed,u.IsDisabled,u.TwoFactorEnabled,u.LockoutEnd,roles.Where(r=>r.UserId==u.Id).Select(r=>r.Name).Order().ToArray(),u.ConcurrencyStamp??"")).ToArray(),page,pageSize,total);
 }
 public async Task<AdminUserDetailDto> User(Guid id,CancellationToken ct)
 {
    var u=await db.Users.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
    return new(await Map(u,ct),await (from m in db.Memberships join p in db.Publishers on m.PublisherId equals p.Id where m.UserId==id orderby p.Name select new AdminMembershipDto(p.Id,p.Name,m.Role.ToString())).ToListAsync(ct));
 }
 public async Task<Page<AdminPublisherDto>> Publishers(string? search,int page,int pageSize,CancellationToken ct)
 {
    Filter(search,page,pageSize); var q=db.Publishers.AsNoTracking(); if(!string.IsNullOrWhiteSpace(search)) q=q.Where(x=>x.Name.Contains(search)); var total=await q.CountAsync(ct);
    var rows=await q.OrderBy(x=>x.Name).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).Select(p=>new AdminPublisherDto(p.Id,p.Name,db.Memberships.Count(m=>m.PublisherId==p.Id),db.Apps.Count(a=>a.PublisherId==p.Id),p.CreatedAt)).ToListAsync(ct);
    return new(rows.Select(x=>x with{CreatedAt=Utc(x.CreatedAt)}).ToArray(),page,pageSize,total);
 }
 public async Task<Page<AdminAppDto>> Apps(string? search,int page,int pageSize,CancellationToken ct)
 {
    Filter(search,page,pageSize); var q=from a in db.Apps.AsNoTracking() join p in db.Publishers on a.PublisherId equals p.Id select new{App=a,Publisher=p.Name};
    if(!string.IsNullOrWhiteSpace(search)) q=q.Where(x=>x.App.Title.Contains(search)||x.App.Identity.Contains(search)); var total=await q.CountAsync(ct);
    var rows=await q.OrderByDescending(x=>x.App.UpdatedAt).ThenBy(x=>x.App.Id).Skip((page-1)*pageSize).Take(pageSize).Select(x=>new AdminAppDto(x.App.Id,x.App.PublisherId,x.Publisher,x.App.Title,x.App.Identity,x.App.Platform.ToString(),x.App.State.ToString(),x.App.UpdatedAt)).ToListAsync(ct);
    return new(rows.Select(x=>x with{UpdatedAt=Utc(x.UpdatedAt)}).ToArray(),page,pageSize,total);
 }
 public async Task<Page<AdminAuditDto>> Audit(string? action,Guid? actor,int page,int pageSize,CancellationToken ct)
 {
    Filter(action,page,pageSize); var q=db.AdminAudit.AsNoTracking(); if(!string.IsNullOrWhiteSpace(action))q=q.Where(x=>x.Action==action);if(actor.HasValue)q=q.Where(x=>x.ActorId==actor);
    var total=await q.CountAsync(ct);var rows=await q.OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).Select(x=>new AdminAuditDto(x.Id,x.ActorId,x.TargetId,x.Action,x.Reason,x.Changes,x.TraceId,x.CreatedAt)).ToListAsync(ct);
    return new(rows.Select(x=>x with{CreatedAt=Utc(x.CreatedAt)}).ToArray(),page,pageSize,total);
 }
 private async Task<AdminUserDto> Mutate(string operation,string key,string reason,object payload,string? secret,string permission,Func<Task<(ApazoneUser User,object Changes)>> action,CancellationToken ct)
 {
    if(!Guid.TryParse(key,out _) || reason.Trim().Length is <5 or >1000)throw new AppException("invalid_operation","شناسه یکتای عملیات و دلیل حداقل ۵ نویسه‌ای لازم است.",422);
    var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{operation,reason,payload}))));
    await using var tx=await db.Database.BeginTransactionAsync(ct);
    await db.Database.ExecuteSqlRawAsync("DECLARE @result int; EXEC @result = sp_getapplock @Resource = 'Apazone.Admin.Users', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000; IF @result < 0 THROW 51001, 'Admin operation lock timeout', 1;",ct);
    await access.Demand(permission,true,ct);
    var existing=await db.AdminOperations.SingleOrDefaultAsync(x=>x.ActorId==session.UserId && x.Key==key,ct);
    var hasher=new PasswordHasher<object>();
    if(existing!=null)
    {
        if(existing.Operation!=operation || existing.RequestHash!=hash || (secret!=null && (existing.SensitiveHash==null || hasher.VerifyHashedPassword(this,existing.SensitiveHash,secret)==PasswordVerificationResult.Failed)))throw new AppException("idempotency_conflict","این شناسه عملیات با اطلاعات متفاوت استفاده شده است.",409);
        return JsonSerializer.Deserialize<AdminUserDto>(existing.Result)!;
    }
    var (user,changes)=await action();
    user.ConcurrencyStamp=Guid.NewGuid().ToString();
    await db.SaveChangesAsync(ct);
    var result=await Map(user,ct);
    db.AdminAudit.Add(new AdminAuditRecord{ActorId=session.UserId,TargetId=user.Id,Action=operation,Reason=reason.Trim(),Changes=JsonSerializer.Serialize(changes),TraceId=session.TraceId});
    db.AdminOperations.Add(new AdminOperation{ActorId=session.UserId,Key=key,Operation=operation,RequestHash=hash,SensitiveHash=secret==null?null:hasher.HashPassword(this,secret),Result=JsonSerializer.Serialize(result)});
    await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return result;
 }
 private async Task<ApazoneUser> Target(Guid id,string version,CancellationToken ct)
 {
    var user=await db.Users.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
    if(string.IsNullOrWhiteSpace(version)||user.ConcurrencyStamp!=version)throw new AppException("version_conflict","اطلاعات کاربر تغییر کرده؛ دوباره بارگذاری کنید.",409);
    var roles=await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId==id select r.Name!).ToListAsync(ct);
    if(roles.Any(r=>AdminPermissions.RoleNames.Contains(r)))await access.Demand(AdminPermissions.RolesWrite,true,ct);
    return user;
 }
 private async Task EnsureOtherRoot(ApazoneUser user,CancellationToken ct)
 {
    var root=await db.Roles.SingleOrDefaultAsync(x=>x.Name=="Admin",ct);
    if(root!=null && await db.UserRoles.AnyAsync(x=>x.UserId==user.Id && x.RoleId==root.Id,ct))
    {
        var count=await (from ur in db.UserRoles join u in db.Users on ur.UserId equals u.Id where ur.RoleId==root.Id && !u.IsDisabled select u.Id).CountAsync(ct);
        if(count<=1)throw new AppException("last_admin","آخرین مدیر کل فعال قابل غیرفعال‌سازی یا حذف نقش نیست.",409);
    }
 }
 public Task<AdminUserDto> CreateUser(string username,string email,string password,string reason,string key,CancellationToken ct)=>Mutate("user.created",key,reason,new{username,email},password,AdminPermissions.UsersWrite,async()=>
 {
    var user=new ApazoneUser{Id=Guid.NewGuid(),UserName=username.Trim(),Email=email.Trim()};
    var result=await users.CreateAsync(user,password);
    if(!result.Succeeded){var duplicate=result.Errors.Any(x=>x.Code.StartsWith("Duplicate",StringComparison.Ordinal));throw new AppException(duplicate?"user_exists":"invalid_user",duplicate?"نام کاربری یا ایمیل قبلاً ثبت شده است.":"اطلاعات کاربر یا رمز عبور با قواعد ثبت‌نام سازگار نیست.",duplicate?409:422);}
    return(user,new{EmailVerified=false,Roles=Array.Empty<string>()});
 },ct);
 public Task<AdminUserDto> ChangeUser(Guid id,bool disabled,string version,string reason,string key,CancellationToken ct)=>Mutate("user.status_changed",key,reason,new{id,disabled,version},null,AdminPermissions.UsersWrite,async()=>
 {
    var user=await Target(id,version,ct);if(id==session.UserId)throw new AppException("self_change","وضعیت حساب خودتان را نمی‌توانید تغییر دهید.",409);if(disabled)await EnsureOtherRoot(user,ct);
    var before=user.IsDisabled;user.IsDisabled=disabled;user.SecurityStamp=Guid.NewGuid().ToString();return(user,new{DisabledBefore=before,DisabledAfter=disabled});
 },ct);
 public Task<AdminUserDto> ChangeRoles(Guid id,string[] roles,string version,string reason,string key,CancellationToken ct)=>Mutate("user.roles_changed",key,reason,new{id,roles=roles.Distinct().Order().ToArray(),version},null,AdminPermissions.RolesWrite,async()=>
 {
    if(roles.Any(x=>!AdminPermissions.RoleNames.Contains(x))||roles.Length!=roles.Distinct().Count())throw new AppException("invalid_role","فهرست نقش‌ها نامعتبر است.",422);
    var user=await Target(id,version,ct);if(id==session.UserId)throw new AppException("self_change","نقش حساب خودتان را نمی‌توانید تغییر دهید.",409);if(!roles.Contains("Admin"))await EnsureOtherRoot(user,ct);
    var before=await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId==id select r.Name!).ToArrayAsync(ct);
    var previousLinks=await db.UserRoles.Where(x=>x.UserId==id).ToListAsync(ct);
    var keepRoleIds=await db.Roles.Where(r=>roles.Contains(r.Name!)).Select(r=>r.Id).ToArrayAsync(ct);
    var platformRoleIds=await db.Roles.Where(r=>AdminPermissions.RoleNames.Contains(r.Name!)).Select(r=>r.Id).ToArrayAsync(ct);
    db.UserRoles.RemoveRange(previousLinks.Where(x=>platformRoleIds.Contains(x.RoleId)&&!keepRoleIds.Contains(x.RoleId)));
    foreach(var roleName in roles){var role=await db.Roles.SingleOrDefaultAsync(x=>x.Name==roleName,ct);if(role==null){role=new IdentityRole<Guid>{Id=Guid.NewGuid(),Name=roleName,NormalizedName=roleName.ToUpperInvariant()};db.Roles.Add(role);}if(!previousLinks.Any(x=>x.RoleId==role.Id))db.UserRoles.Add(new IdentityUserRole<Guid>{UserId=id,RoleId=role.Id});}
    user.SecurityStamp=Guid.NewGuid().ToString();return(user,new{RolesBefore=before,RolesAfter=roles});
 },ct);
 public Task<AdminUserDto> RevokeSessions(Guid id,string version,string reason,string key,CancellationToken ct)=>Mutate("user.sessions_revoked",key,reason,new{id,version},null,AdminPermissions.UsersWrite,async()=>{var user=await Target(id,version,ct);user.SecurityStamp=Guid.NewGuid().ToString();return(user,new{SessionsRevoked=true});},ct);
 public Task<AdminUserDto> Unlock(Guid id,string version,string reason,string key,CancellationToken ct)=>Mutate("user.unlocked",key,reason,new{id,version},null,AdminPermissions.UsersWrite,async()=>{var user=await Target(id,version,ct);user.LockoutEnd=null;user.AccessFailedCount=0;user.SecurityStamp=Guid.NewGuid().ToString();return(user,new{Unlocked=true});},ct);
}