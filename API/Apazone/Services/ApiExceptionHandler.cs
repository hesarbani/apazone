using Apazone.Application.Abstractions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
namespace Apazone.Api.Services;
public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, code, message) = exception switch
        {
            AppException e => (e.Status, e.Code, e.Message),
            ArgumentException e => (422, "validation_failed", e.Message),
            InvalidOperationException e when e.Message.StartsWith("فقط") => (409, "invalid_state", e.Message),
            Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException => (409, "version_conflict", "اطلاعات تغییر کرده؛ دوباره بارگذاری کنید."),
            SqlException => (503, "database_unavailable", "پایگاه داده در دسترس نیست؛ دوباره تلاش کنید."),
            _ => (500, "internal_error", "خطای داخلی؛ با شناسه پیگیری به پشتیبانی اطلاع دهید.")
        };
        if (status >= 500) logger.LogError(exception, "Request failed {TraceId}", context.TraceIdentifier);
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new { code, message, traceId = context.TraceIdentifier }, ct);
        return true;
    }
}