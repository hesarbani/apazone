using System.Security.Claims;
using Apazone.Application.Abstractions;
namespace Apazone.Api.Services;
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid UserId => Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new AppException("unauthorized", "ابتدا وارد حساب شوید.", 401);
}