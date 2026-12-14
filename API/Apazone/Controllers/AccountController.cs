using Apazone.Api.Services;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Apazone.Infrastructure.Persistence;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Apazone.Api.Controllers;

[ApiController, Route("api/v1/auth")]
public sealed class AccountController(UserManager<ApazoneUser> users, SignInManager<ApazoneUser> signIn, IAntiforgery antiforgery, IWebHostEnvironment environment) : ControllerBase
{
    public sealed record Credentials([Required, EmailAddress, MaxLength(254)] string Email, [Required, MinLength(12), MaxLength(128)] string Password);

    public sealed record LoginCredentials([Required, MaxLength(254)] string Email, [Required, MaxLength(128)] string Password);
    public sealed record SessionDto(bool Authenticated, string? Email, string CsrfToken, string? Username, bool IsAdmin);
    [HttpGet("session"), ProducesResponseType(typeof(SessionDto), 200)]
    public IActionResult Session() => Ok(new SessionDto(User.Identity?.IsAuthenticated == true, User.FindFirstValue(ClaimTypes.Email), antiforgery.GetAndStoreTokens(HttpContext).RequestToken!, User.Identity?.Name, User.IsInRole("Admin")));

    [HttpPost("register"), RequireCsrf, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(Credentials body)
    {
        if (!environment.IsDevelopment()) return StatusCode(503, new { code = "registration_unavailable", message = "ثبت‌نام عمومی تا تکمیل تأیید هویت فعال نیست." });
        var user = new ApazoneUser { Id = Guid.NewGuid(), Email = body.Email.Trim(), UserName = body.Email.Trim() };
        var result = await users.CreateAsync(user, body.Password);
        // Do not expose whether an account already exists.
        if (!result.Succeeded) return BadRequest(new { code = "registration_failed", message = "ثبت‌نام انجام نشد؛ اطلاعات را بررسی کنید یا وارد حساب شوید." });
        return StatusCode(201, new { message = "حساب ساخته شد؛ اکنون وارد شوید." });
    }

    [HttpPost("login"), RequireCsrf, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginCredentials body)
    {
        var account = await users.FindByNameAsync(body.Email.Trim());
        if(account?.IsDisabled == true) return Unauthorized(new { code = "login_failed", message = "ورود ناموفق بود." });
        var result = await signIn.PasswordSignInAsync(body.Email.Trim(), body.Password, false, true);
        if(result.RequiresTwoFactor) return StatusCode(409,new {code="admin_login_required",message="برای ورود دومرحله‌ای حساب مدیریتی، از ورود مدیریت کل استفاده کنید."});
        if (!result.Succeeded) return Unauthorized(new { code = "login_failed", message = "ورود ناموفق بود؛ اطلاعات را بررسی کنید یا بعداً تلاش کنید." });
        return NoContent();
    }

    [HttpPost("logout"), Authorize, RequireCsrf]
    public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return NoContent(); }
}