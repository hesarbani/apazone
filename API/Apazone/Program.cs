using Apazone.Application.Admin;
using Apazone.Application.Distribution;
using Apazone.Infrastructure.Distribution;
using Apazone.Infrastructure.Admin;
using Apazone.Api.Admin;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Apazone.Api.Services;
using Apazone.Application.Abstractions;
using Apazone.Application.Features;
using Apazone.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Configure ConnectionStrings__DefaultConnection for SQL Server.");
builder.Services.AddDbContext<ApazoneDbContext>(o => o.UseSqlServer(connection));
builder.Services.AddIdentity<ApazoneUser, IdentityRole<Guid>>(o =>
{
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 12;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    o.SignIn.RequireConfirmedEmail = !builder.Environment.IsDevelopment();
}).AddEntityFrameworkStores<ApazoneDbContext>().AddDefaultTokenProviders();
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "apazone.session"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromHours(8); o.SlidingExpiration = false;
    o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return ctx.Response.WriteAsJsonAsync(new { code = "unauthorized", message = "ابتدا وارد حساب شوید." }); };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return ctx.Response.WriteAsJsonAsync(new { code = "forbidden", message = "دسترسی ندارید." }); };
});
builder.Services.AddAntiforgery(o => { o.HeaderName = "X-CSRF-TOKEN"; o.Cookie.Name = "apazone.csrf"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Strict; o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always; });
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IPublisherRepository, PublisherRepository>();
builder.Services.AddScoped<IAppRepository, AppRepository>();
builder.Services.AddMediatR(c => { c.RegisterServicesFromAssemblyContaining<CreateApp>(); c.AddOpenBehavior(typeof(PublisherAuthorization<,>)); c.AddOpenBehavior(typeof(AdminAuthorization<,>)); });
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(o => o.InvalidModelStateResponseFactory = context =>
    new Microsoft.AspNetCore.Mvc.UnprocessableEntityObjectResult(new {
        code = "validation_failed", message = "اطلاعات فرم معتبر نیست؛ فیلدها را بررسی کنید.", traceId = context.HttpContext.TraceIdentifier,
        fieldErrors = context.ModelState.Where(x => x.Value?.Errors.Count > 0).ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e => e.ErrorMessage).ToArray())
    }));
builder.Services.AddEndpointsApiExplorer(); builder.Services.AddSwaggerGen(o => { o.SchemaFilter<RequiredPropertiesSchemaFilter>(); o.CustomSchemaIds(t => t.IsGenericType ? t.Name.Split('`')[0] + string.Concat(t.GetGenericArguments().Select(a => a.Name)) : t.FullName!.Replace("+", ".")); });
builder.Services.AddExceptionHandler<ApiExceptionHandler>(); builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.OnRejected = async (c, ct) => { if(c.Lease.TryGetMetadata(MetadataName.RetryAfter,out var retry)) c.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retry.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture); await c.HttpContext.Response.WriteAsJsonAsync(new{code="rate_limited",message="تعداد درخواست‌ها زیاد است؛ کمی بعد تلاش کنید."},ct); };
    o.AddPolicy("admin",ctx=>RateLimitPartition.GetFixedWindowLimiter(ctx.User.Identity?.IsAuthenticated==true?ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value:ctx.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=120,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("downloads", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddScoped<IUserStore<ApazoneUser>,ProtectedIdentityStore>();
builder.Services.AddScoped<IAdminSession,AdminSession>();
builder.Services.AddScoped<IAdminAccess,AdminAccess>();
builder.Services.AddScoped<IAdminRepository,AdminRepository>();
builder.Services.AddScoped<IArtifactStorage,ArtifactStorage>();
builder.Services.AddScoped<IDistributionRepository,DistributionRepository>();
builder.Services.AddScoped<AdminAuthService>();
builder.Services.AddAuthentication().AddCookie(AdminSchemes.Cookie,o=>AdminSecurity.ConfigureCookie(o,false,builder.Environment.IsDevelopment())).AddCookie(AdminSchemes.Enrollment,o=>AdminSecurity.ConfigureCookie(o,true,builder.Environment.IsDevelopment()));
builder.Services.AddAuthorization(o=>o.AddPolicy(AdminSchemes.Policy,p=>p.AddAuthenticationSchemes(AdminSchemes.Cookie).RequireAuthenticatedUser().RequireAssertion(ctx=>ctx.User.HasClaim("amr","mfa") || (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("AdminSecurity:DevelopmentPasswordOnly") && ctx.User.HasClaim("amr","pwd")))));
var dataProtection=builder.Services.AddDataProtection().SetApplicationName("Apazone");
if(!builder.Environment.IsDevelopment())
{
    var keyPath=builder.Configuration["DataProtection:KeyPath"];
    if(string.IsNullOrWhiteSpace(keyPath)||!Path.IsPathFullyQualified(keyPath)||Path.GetFullPath(keyPath).StartsWith(Path.GetFullPath(builder.Environment.ContentRootPath),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Production requires a persistent, private DataProtection__KeyPath outside the application directory.");
    if(!OperatingSystem.IsWindows())throw new InvalidOperationException("Production key protection is configured for Windows/IIS with DPAPI.");
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keyPath)).ProtectKeysWithDpapi();
}
var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
else { app.UseHsts(); app.UseHttpsRedirection(); }
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "same-origin";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseAuthentication(); app.Use(AdminSecurity.SelectPrincipal); app.UseRateLimiter(); app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/v1/health/live", () => Results.Ok(new { status = "up" }));
app.MapGet("/api/v1/health/ready", async (ApazoneDbContext db, CancellationToken ct) =>
{
    try { return await db.Database.CanConnectAsync(ct) && !(await db.Database.GetPendingMigrationsAsync(ct)).Any() ? Results.Ok(new { status = "ready" }) : Results.StatusCode(503); }
    catch { return Results.StatusCode(503); }
});
app.Run();
public partial class Program { }