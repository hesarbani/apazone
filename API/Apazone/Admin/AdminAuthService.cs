using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Apazone.Application.Admin;
using Apazone.Application.Abstractions;
using Apazone.Domain.Operations;
using Apazone.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
namespace Apazone.Api.Admin;
public sealed class AdminAuthService(UserManager<ApazoneUser> users,SignInManager<ApazoneUser> signIn,ApazoneDbContext db,IHttpContextAccessor accessor)
{
 public bool PasswordOnly => AdminSecurity.AllowPasswordOnly(Http.RequestServices);
 private HttpContext Http=>accessor.HttpContext!;
 private static string Hash(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
 public async Task<ApazoneUser> Current(CancellationToken ct)
 {
    var id=Guid.TryParse(Http.User.FindFirstValue(ClaimTypes.NameIdentifier),out var value)?value:Guid.Empty;
    return await db.Users.SingleOrDefaultAsync(x=>x.Id==id && !x.IsDisabled,ct)??throw new AppException("unauthorized","نشست مدیریت معتبر نیست.",401);
 }
 public async Task Issue(ApazoneUser user,bool enrollment,bool passwordOnly=false)
 {
    var principal=await signIn.CreateUserPrincipalAsync(user);
    var claims=principal.Claims.Where(x=>x.Type is not "amr" and not "admin_stamp" and not "admin_auth_at").ToList();
    claims.Add(new("admin_stamp",user.SecurityStamp!));claims.Add(new("admin_auth_at",DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)));
    if(!enrollment)claims.Add(new("amr",passwordOnly?"pwd":"mfa"));
    var scheme=enrollment?AdminSchemes.Enrollment:AdminSchemes.Cookie;
    await Http.SignInAsync(scheme,new ClaimsPrincipal(new ClaimsIdentity(claims,scheme)),new AuthenticationProperties{IsPersistent=false,AllowRefresh=false,ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(enrollment?5:20)});
    if(!enrollment)await Http.SignOutAsync(AdminSchemes.Enrollment);
 }
 public async Task<ApazoneUser?> Password(string username,string password,CancellationToken ct)
 {
    var user=await users.FindByNameAsync(username.Trim());
    if(user==null || user.IsDisabled)return null;
    if(AdminPermissions.ForRoles(await users.GetRolesAsync(user)).Length==0)return null;
    return (await signIn.CheckPasswordSignInAsync(user,password,true)).Succeeded?user:null;
 }
 public async Task<bool> Factor(ApazoneUser user,string? code,string? recovery,CancellationToken ct)
 {
    if(!string.IsNullOrWhiteSpace(recovery))
    {
        var hash=Hash(recovery.Trim());
        return await db.AdminRecoveryCodes.Where(x=>x.UserId==user.Id && x.Hash==hash && x.UsedAt==null).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.UsedAt,DateTime.UtcNow),ct)==1;
    }
    code=code?.Replace(" ","").Replace("-","");
    if(code is null || code.Length!=6 || !code.All(char.IsAsciiDigit) || !await users.VerifyTwoFactorTokenAsync(user,TokenOptions.DefaultAuthenticatorProvider,code))return false;
    await db.AdminMfaUses.Where(x=>x.ExpiresAt<DateTime.UtcNow).ExecuteDeleteAsync(ct);
    var use=new AdminMfaUse{UserId=user.Id,CodeHash=Hash(code),ExpiresAt=DateTime.UtcNow.AddMinutes(5)};db.AdminMfaUses.Add(use);
    try{await db.SaveChangesAsync(ct);return true;}catch(DbUpdateException e)when(e.InnerException is SqlException{Number:2601 or 2627}){db.Entry(use).State=EntityState.Detached;return false;}
 }
 public async Task<string[]> RecoveryCodes(ApazoneUser user,CancellationToken ct)
 {
    await db.AdminRecoveryCodes.Where(x=>x.UserId==user.Id).ExecuteDeleteAsync(ct);
    var codes=Enumerable.Range(0,10).Select(_=>Convert.ToHexString(RandomNumberGenerator.GetBytes(12)).ToLowerInvariant()).ToArray();
    db.AdminRecoveryCodes.AddRange(codes.Select(c=>new AdminRecoveryCode{UserId=user.Id,Hash=Hash(c)}));await db.SaveChangesAsync(ct);return codes;
 }
 public async Task Audit(Guid actor,string action,string reason,CancellationToken ct)
 {
    db.AdminAudit.Add(new AdminAuditRecord{ActorId=actor,TargetId=actor==Guid.Empty?null:actor,Action=action,Reason=reason,TraceId=Http.TraceIdentifier});await db.SaveChangesAsync(ct);
 }
}