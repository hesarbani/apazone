using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
namespace Apazone.Api.Services;
public sealed class RequireCsrfAttribute() : TypeFilterAttribute(typeof(CsrfFilter));
public sealed class CsrfFilter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        try { await antiforgery.ValidateRequestAsync(context.HttpContext); }
        catch (AntiforgeryValidationException)
        {
            context.Result = new BadRequestObjectResult(new { code = "csrf_invalid", message = "نشست فرم معتبر نیست؛ دوباره تلاش کنید.", traceId = context.HttpContext.TraceIdentifier });
        }
    }
}