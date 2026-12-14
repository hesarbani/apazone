using System.Security.Claims;
using Apazone.Application.Admin;
namespace Apazone.Api.Admin;
public static class AdminSchemes { public const string Cookie="Apazone.Admin",Enrollment="Apazone.Admin.Enrollment",Policy="AdminPortal"; }
public sealed class AdminSession(IHttpContextAccessor accessor) : IAdminSession
{
 private ClaimsPrincipal? User=>accessor.HttpContext?.User;
 public Guid UserId=>Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:Guid.Empty;
 public string SecurityStamp=>User?.FindFirstValue("admin_stamp")??"";
 public bool DevelopmentPasswordOnly=>accessor.HttpContext is { } http && AdminSecurity.AllowPasswordOnly(http.RequestServices) && User?.HasClaim("amr","pwd")==true;
 public bool Mfa=>User?.HasClaim("amr","mfa")==true;
 public DateTime AuthenticatedAt=>long.TryParse(User?.FindFirstValue("admin_auth_at"),out var n)?DateTimeOffset.FromUnixTimeSeconds(n).UtcDateTime:DateTime.MinValue;
 public string TraceId=>accessor.HttpContext?.TraceIdentifier??"";
}