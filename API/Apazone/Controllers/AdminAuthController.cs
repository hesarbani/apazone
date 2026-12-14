using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Apazone.Api.Admin;
using Apazone.Api.Services;
using Apazone.Application.Admin;
using Apazone.Infrastructure.Persistence;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Apazone.Api.Controllers;
[ApiController,Route("api/v1/admin/auth")]
public sealed class AdminAuthController(AdminAuthService auth,UserManager<ApazoneUser> users,IAntiforgery csrf,IAdminAccess access,ApazoneDbContext db) : ControllerBase
{
 public sealed record LoginBody([Required,MaxLength(254)]string Username,[Required,MaxLength(128)]string Password,[MaxLength(10)]string? Code=null,[MaxLength(100)]string? RecoveryCode=null);
 public sealed record FactorBody([Required,RegularExpression("^[0-9]{6}$")]string Code);
 public sealed record ReauthBody([Required,MaxLength(128)]string Password,[MaxLength(10)]string? Code=null,[MaxLength(100)]string? RecoveryCode=null);
 public sealed record SessionDto(bool Authenticated,bool Enrollment,string? Username,string[] Permissions,DateTime? FreshUntil,string CsrfToken);
 public sealed record LoginResult(string Status);
 public sealed record SetupBody([EmailAddress,MaxLength(254)]string? Email=null);
 public sealed record SetupDto(string Key,string Uri);
 public sealed record RecoveryDto(string[] Codes);
 [HttpGet("session"),AllowAnonymous,EnableRateLimiting("admin"),ProducesResponseType(typeof(SessionDto),200)]
 public async Task<IActionResult> Session(CancellationToken ct)
 {
    var ticket=await HttpContext.AuthenticateAsync(AdminSchemes.Cookie);var enrollment=await HttpContext.AuthenticateAsync(AdminSchemes.Enrollment);
    var session=HttpContext.RequestServices.GetRequiredService<IAdminSession>();
    return Ok(new SessionDto(ticket.Succeeded,enrollment.Succeeded && !auth.PasswordOnly,User.Identity?.Name,ticket.Succeeded?await access.Permissions(ct):[],ticket.Succeeded?session.AuthenticatedAt.AddMinutes(5):null,csrf.GetAndStoreTokens(HttpContext).RequestToken!));
 }
 [HttpPost("login"),AllowAnonymous,RequireCsrf,EnableRateLimiting("auth"),ProducesResponseType(typeof(LoginResult),200)]
 public async Task<IActionResult> Login(LoginBody body,CancellationToken ct)
 {
    var user=await auth.Password(body.Username,body.Password,ct);
    if(user==null){await auth.Audit(Guid.Empty,"auth.login_failed","invalid_credentials",ct);return Unauthorized(new{code="login_failed",message="ورود ناموفق بود؛ اطلاعات را بررسی کنید یا بعداً تلاش کنید."});}
    if(auth.PasswordOnly){await auth.Audit(user.Id,"auth.development_password_login","temporary_development_only",ct);await auth.Issue(user,false,true);return Ok(new LoginResult("authenticated"));}
    if(!user.TwoFactorEnabled){await auth.Issue(user,true);return Ok(new LoginResult("enrollment_required"));}
    if(string.IsNullOrWhiteSpace(body.Code)&&string.IsNullOrWhiteSpace(body.RecoveryCode))return Ok(new LoginResult("mfa_required"));
    if(!await auth.Factor(user,body.Code,body.RecoveryCode,ct)){await users.AccessFailedAsync(user);await auth.Audit(user.Id,"auth.mfa_failed","invalid_factor",ct);return Unauthorized(new{code="mfa_failed",message="کد تأیید معتبر نیست یا قبلاً استفاده شده است."});}
    await users.ResetAccessFailedCountAsync(user);await auth.Audit(user.Id,"auth.login_succeeded","mfa",ct);await auth.Issue(user,false);return Ok(new LoginResult("authenticated"));
 }
 [HttpPost("mfa/setup"),Authorize(AuthenticationSchemes=AdminSchemes.Enrollment),RequireCsrf,EnableRateLimiting("auth"),ProducesResponseType(typeof(SetupDto),200)]
 public async Task<IActionResult> Setup(SetupBody body,CancellationToken ct)
 {
    var user=await auth.Current(ct);if(user.TwoFactorEnabled)return Conflict();
        if(string.IsNullOrWhiteSpace(user.Email))
    {
        if(string.IsNullOrWhiteSpace(body.Email))return UnprocessableEntity(new{code="email_required",message="برای تکمیل امنیت حساب، ایمیل معتبر خود را وارد کنید."});
        var emailResult=await users.SetEmailAsync(user,body.Email.Trim());
        if(!emailResult.Succeeded)return UnprocessableEntity(new{code="invalid_email",message="ایمیل معتبر و استفاده‌نشده وارد کنید."});
        await auth.Audit(user.Id,"auth.email_attached","mfa_enrollment",ct);
    }
    var key=await users.GetAuthenticatorKeyAsync(user);if(string.IsNullOrEmpty(key)){var result=await users.ResetAuthenticatorKeyAsync(user);if(!result.Succeeded)return StatusCode(503);key=await users.GetAuthenticatorKeyAsync(user);}
    await auth.Issue(user,true);
    var label=Uri.EscapeDataString("Apazone Admin:"+user.UserName);return Ok(new SetupDto(key!, $"otpauth://totp/{label}?secret={key}&issuer=Apazone%20Admin&digits=6&period=30"));
 }
 [HttpPost("mfa/confirm"),Authorize(AuthenticationSchemes=AdminSchemes.Enrollment),RequireCsrf,EnableRateLimiting("auth"),ProducesResponseType(typeof(RecoveryDto),200)]
 public async Task<IActionResult> Confirm(FactorBody body,CancellationToken ct)
 {
    var user=await auth.Current(ct);if(user.TwoFactorEnabled)return Conflict();
    await using var tx=await db.Database.BeginTransactionAsync(ct);
    if(!await auth.Factor(user,body.Code,null,ct)){await tx.RollbackAsync(ct);await users.AccessFailedAsync(user);return Unauthorized(new{code="mfa_failed",message="کد تأیید معتبر نیست یا قبلاً استفاده شده است."});}
    var result=await users.SetTwoFactorEnabledAsync(user,true);if(!result.Succeeded)return StatusCode(503);
    await users.UpdateSecurityStampAsync(user);var codes=await auth.RecoveryCodes(user,ct);await auth.Audit(user.Id,"auth.mfa_enabled","enrollment",ct);await tx.CommitAsync(ct);await auth.Issue(user,false);return Ok(new RecoveryDto(codes));
 }
 [HttpPost("reauth"),Authorize(Policy=AdminSchemes.Policy),RequireCsrf,EnableRateLimiting("auth")]
 public async Task<IActionResult> Reauth(ReauthBody body,CancellationToken ct)
 {
    var current=await auth.Current(ct);var user=await auth.Password(current.UserName!,body.Password,ct);
    if(user==null)return Unauthorized(new{code="reauth_failed",message="تأیید مجدد ناموفق بود."});
    if(auth.PasswordOnly){await auth.Audit(user.Id,"auth.development_password_reauthenticated","temporary_development_only",ct);await auth.Issue(user,false,true);return NoContent();}
    if(!await auth.Factor(user,body.Code,body.RecoveryCode,ct)){await users.AccessFailedAsync(user);return Unauthorized(new{code="mfa_failed",message="کد تأیید معتبر نیست یا قبلاً استفاده شده است."});}
    await users.ResetAccessFailedCountAsync(user);await auth.Audit(user.Id,"auth.reauthenticated","mfa",ct);await auth.Issue(user,false);return NoContent();
 }
 [HttpPost("recovery-codes"),Authorize(Policy=AdminSchemes.Policy),RequireCsrf,EnableRateLimiting("auth"),ProducesResponseType(typeof(RecoveryDto),200)]
 public async Task<IActionResult> Recovery(CancellationToken ct)
 {
    await access.Demand(AdminPermissions.Dashboard,true,ct);var user=await auth.Current(ct);await using var tx=await db.Database.BeginTransactionAsync(ct);var codes=await auth.RecoveryCodes(user,ct);await auth.Audit(user.Id,"auth.recovery_regenerated","recent_mfa",ct);await tx.CommitAsync(ct);return Ok(new RecoveryDto(codes));
 }
 [HttpPost("logout"),AllowAnonymous,RequireCsrf]
 public async Task<IActionResult> Logout(){await HttpContext.SignOutAsync(AdminSchemes.Cookie);await HttpContext.SignOutAsync(AdminSchemes.Enrollment);return NoContent();}
}