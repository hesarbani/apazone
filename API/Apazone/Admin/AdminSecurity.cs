using System.Security.Claims;
using Apazone.Application.Admin;
using Apazone.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace Apazone.Api.Admin;
public static class AdminSecurity
{
 public static bool AllowPasswordOnly(IServiceProvider services) => services.GetRequiredService<IWebHostEnvironment>().IsDevelopment() && services.GetRequiredService<IConfiguration>().GetValue<bool>("AdminSecurity:DevelopmentPasswordOnly");
 public static void ConfigureCookie(CookieAuthenticationOptions o,bool enrollment,bool development)
 {
    o.Cookie.Name=enrollment?"apazone.admin.enrollment":"apazone.admin";o.Cookie.Path="/api/v1/admin";o.Cookie.HttpOnly=true;o.Cookie.SameSite=SameSiteMode.Strict;
    o.Cookie.SecurePolicy=development?CookieSecurePolicy.SameAsRequest:CookieSecurePolicy.Always;o.ExpireTimeSpan=TimeSpan.FromMinutes(enrollment?5:20);o.SlidingExpiration=false;
    o.Events.OnRedirectToLogin=c=>{c.Response.StatusCode=401;return c.Response.WriteAsJsonAsync(new{code="admin_unauthorized",message="ورود مدیریت لازم است."});};
    o.Events.OnRedirectToAccessDenied=c=>{c.Response.StatusCode=403;return c.Response.WriteAsJsonAsync(new{code="admin_forbidden",message="اجازه دسترسی ندارید."});};
    o.Events.OnValidatePrincipal=async c=>
    {
        var db=c.HttpContext.RequestServices.GetRequiredService<ApazoneDbContext>();
        var id=Guid.TryParse(c.Principal?.FindFirstValue(ClaimTypes.NameIdentifier),out var value)?value:Guid.Empty;
        var user=await db.Users.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,c.HttpContext.RequestAborted);
        var roles=await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId==id select r.Name!).ToArrayAsync(c.HttpContext.RequestAborted);
        if(user==null || user.IsDisabled || string.IsNullOrEmpty(user.SecurityStamp) || user.SecurityStamp!=c.Principal?.FindFirstValue("admin_stamp") || AdminPermissions.ForRoles(roles).Length==0 || (enrollment && (user.TwoFactorEnabled || user.LockoutEnd>DateTimeOffset.UtcNow)) || (!enrollment && !((user.TwoFactorEnabled && c.Principal?.HasClaim("amr","mfa")==true) || (AllowPasswordOnly(c.HttpContext.RequestServices) && c.Principal?.HasClaim("amr","pwd")==true))))
        {c.RejectPrincipal();await c.HttpContext.SignOutAsync(enrollment?AdminSchemes.Enrollment:AdminSchemes.Cookie);}
    };
 }
 public static async Task SelectPrincipal(HttpContext ctx,Func<Task> next)
 {
    if(ctx.Request.Path.StartsWithSegments("/api/v1/admin"))
    {
        var ticket=await ctx.AuthenticateAsync(AdminSchemes.Cookie);
        if(!ticket.Succeeded)ticket=await ctx.AuthenticateAsync(AdminSchemes.Enrollment);
        ctx.User=ticket.Succeeded?ticket.Principal!:new ClaimsPrincipal(new ClaimsIdentity());
    }
    await next();
 }
}