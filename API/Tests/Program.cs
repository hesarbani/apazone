using Apazone.Application.Abstractions;
using Apazone.Application.Features;
using Apazone.Domain.Apps;
using Apazone.Domain.Publishers;
using Apazone.Infrastructure.Persistence;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

var passed = 0;
void Check(bool condition, string name) { if (!condition) throw new Exception("FAIL: " + name); Console.WriteLine("PASS: " + name); passed++; }
void Invalid(Action action, string name) { try { action(); } catch (ArgumentException) { Check(true, name); return; } throw new Exception("FAIL: " + name); }
async Task Reject(Func<Task> action, int status, string name) { try { await action(); } catch (AppException e) when (e.Status == status) { Check(true, name); return; } throw new Exception("FAIL: " + name); }
Invalid(() => Publisher.Create(" "), "Publisher name validation");
Invalid(() => StoreApp.Create(Guid.NewGuid(), AppPlatform.Android, "bad", "عنوان", "", "ابزار"), "App identity validation");
Invalid(() => StoreApp.Create(Guid.NewGuid(), (AppPlatform)99, "ir.test.app", "عنوان", "", "ابزار"), "Unknown platform rejected");
Invalid(() => StoreApp.Create(Guid.NewGuid(), AppPlatform.Android, "ir.test.app", "x", "", "ابزار"), "Title length validation");
Check(!typeof(StoreApp).Assembly.GetReferencedAssemblies().Any(a => a.Name!.Contains("EntityFramework") || a.Name.Contains("AspNetCore")), "Domain has no persistence or web dependency");
Check(!typeof(CreateApp).Assembly.GetReferencedAssemblies().Any(a => a.Name!.Contains("Infrastructure") || a.Name.Contains("AspNetCore")), "Application dependency direction");

var databaseName = "Apazone_Test_" + Guid.NewGuid().ToString("N");
var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("APAZONE_TEST_SQL") ?? "Server=localhost;Integrated Security=true;Encrypt=true;TrustServerCertificate=true") { InitialCatalog = databaseName };
var services = new ServiceCollection();
services.AddLogging();
services.AddDbContext<ApazoneDbContext>(o => o.UseSqlServer(cs.ConnectionString));
services.AddScoped<TestUser>(); services.AddScoped<ICurrentUser>(s => s.GetRequiredService<TestUser>());
services.AddScoped<IPublisherRepository, PublisherRepository>(); services.AddScoped<IAppRepository, AppRepository>();
services.AddMediatR(c => { c.RegisterServicesFromAssemblyContaining<CreateApp>(); c.AddOpenBehavior(typeof(PublisherAuthorization<,>)); });
await using var provider = services.BuildServiceProvider();
try
{
    await using (var scope = provider.CreateAsyncScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();
        await db.Database.MigrateAsync();
        Check(!(await db.Database.GetPendingMigrationsAsync()).Any(), "Initial migration applied to real SQL Server");
    }
    var a = Guid.NewGuid(); var b = Guid.NewGuid(); var analyst = Guid.NewGuid();
    await using (var scope = provider.CreateAsyncScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();
        foreach (var id in new[] { a, b, analyst }) db.Users.Add(new ApazoneUser { Id = id, UserName = id.ToString(), NormalizedUserName = id.ToString().ToUpperInvariant() });
        await db.SaveChangesAsync();
    }
    async Task<T> Send<T>(Guid actor, IRequest<T> request)
    {
        await using var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TestUser>().UserId = actor;
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }
    var orgA = await Send(a, new CreatePublisher("ناشر الف")); var orgB = await Send(b, new CreatePublisher("ناشر ب"));
    Check((await Send(a, new ListPublishers())).Count == 1, "Publisher membership isolation");
    var app = await Send(a, new CreateApp(orgA.Id, AppPlatform.Android, "ir.apazone.test", "برنامه آزمایشی", "خلاصه", "ابزار"));
    Check(Convert.FromBase64String(app.Version).Length == 8, "SQL Server rowversion generated");
    await Reject(async () => await Send(b, new ListApps(orgA.Id, null)), 404, "Cross-tenant collection blocked");
    await Reject(async () => await Send(b, new GetApp(orgB.Id, app.Id)), 404, "Nested cross-tenant resource blocked");
    await Reject(async () => await Send(b, new CreateApp(orgB.Id, AppPlatform.Android, "ir.apazone.test", "برنامه تکراری", "", "ابزار")), 409, "Global platform identity uniqueness");
    var edited = await Send(a, new EditApp(orgA.Id, app.Id, app.Version, "عنوان تازه", "خلاصه تازه", "توضیح", "ابزار"));
    Check(edited.Title == "عنوان تازه" && edited.Version != app.Version, "Persisted edit changes concurrency token");
    await Reject(async () => await Send(a, new EditApp(orgA.Id, app.Id, app.Version, "ویرایش قدیمی", "", "", "ابزار")), 409, "Stale edit rejected");
    Check((await Send(a, new GetCatalog(null))).Total == 0, "Draft never appears in public catalog");
    Check((await Send(a, new GetDashboard(orgA.Id))).DraftApps == 1, "Dashboard derived from persisted state");
    await using (var scope = provider.CreateAsyncScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ApazoneDbContext>();
        db.Memberships.Add(new Membership { PublisherId = orgA.Id, UserId = analyst, Role = PublisherRole.Analyst }); await db.SaveChangesAsync();
        Check(await db.Outbox.CountAsync() == 2, "Create and edit append outbox records");
        Check(await db.AuditRecords.CountAsync() == 4, "Publisher and app changes audited");
    }
    Check((await Send(analyst, new ListApps(orgA.Id, null))).Total == 1, "Analyst can read scoped apps");
    await Reject(async () => await Send(analyst, new CreateApp(orgA.Id, AppPlatform.Android, "ir.apazone.analyst", "غیرمجاز", "", "ابزار")), 403, "Analyst cannot write");
    Check((await Send(a, new ListApps(orgA.Id, "عنوان"))).Total == 1, "Search filters persisted apps");
    await Reject(async () => await Send(a, new ListApps(orgA.Id, null, 0)), 422, "Invalid pagination rejected");
    Console.WriteLine($"RESULT: {passed} checks passed against {databaseName}");
}
finally
{
    // Only remove the isolated database created by this test invocation.
    if (!databaseName.StartsWith("Apazone_Test_", StringComparison.Ordinal)) throw new InvalidOperationException("Unsafe test database name");
    await using var scope = provider.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ApazoneDbContext>().Database.EnsureDeletedAsync();
}
sealed class TestUser : ICurrentUser { public Guid UserId { get; set; } }