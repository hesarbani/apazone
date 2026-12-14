using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Apazone.Application.Abstractions;
using Apazone.Domain.Apps;
using Apazone.Domain.Publishers;
using Apazone.Domain.Operations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Apazone.Infrastructure.Persistence;

public sealed class PublisherRepository(ApazoneDbContext db) : IPublisherRepository
{
    public async Task<IReadOnlyList<PublisherDto>> List(Guid userId, CancellationToken ct) =>
        await (from m in db.Memberships.AsNoTracking() join p in db.Publishers on m.PublisherId equals p.Id where m.UserId == userId orderby p.CreatedAt select new PublisherDto(p.Id, p.Name, m.Role)).ToListAsync(ct);

    public async Task<PublisherDto> Create(Guid userId, string name, CancellationToken ct)
    {
        var publisher = Publisher.Create(name);
        db.Publishers.Add(publisher);
        db.Memberships.Add(new Membership { PublisherId = publisher.Id, UserId = userId, Role = PublisherRole.Owner });
        db.AuditRecords.Add(new AuditRecord { PublisherId = publisher.Id, ActorId = userId, Action = "publisher.created", ResourceId = publisher.Id });
        await db.SaveChangesAsync(ct);
        return new(publisher.Id, publisher.Name, PublisherRole.Owner);
    }

    public async Task RequireRole(Guid userId, Guid publisherId, bool write, CancellationToken ct)
    {
        var membership = await db.Memberships.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId && x.PublisherId == publisherId, ct);
        if (membership is null) throw new AppException("publisher_not_found", "ناشر در دسترس نیست.", 404);
        if (write && membership.Role is not (PublisherRole.Owner or PublisherRole.PublisherAdmin or PublisherRole.ContentEditor))
            throw new AppException("forbidden", "اجازه ویرایش برنامه را ندارید.", 403);
    }
}

public sealed class AppRepository(ApazoneDbContext db,IHostEnvironment? environment=null) : IAppRepository
{
    private static AppDto Map(StoreApp a) => new(a.Id, a.Platform, a.Identity, a.Title, a.Summary, a.Description, a.Category, a.State, DateTime.SpecifyKind(a.UpdatedAt, DateTimeKind.Utc), Convert.ToBase64String(a.Version));

    private async Task<Page<AppDto>> Page(IQueryable<StoreApp> query, string? search, int page, int pageSize, CancellationToken ct)
    {
        if (page < 1 || page > 100000 || pageSize is < 1 or > 100 || search?.Length > 100) throw new AppException("invalid_filter", "پارامترهای جست‌وجو نامعتبر است.", 422);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(a => a.Title.Contains(search) || a.Identity.Contains(search));
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(a => a.CreatedAt).ThenBy(a => a.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var ids=items.Select(a=>a.Id).ToArray();var demos=await db.StoreReleases.Where(r=>ids.Contains(r.AppId)&&r.IsDemo&&r.RetiredAt==null).Select(r=>r.AppId).ToArrayAsync(ct);
        return new(items.Select(a=>Map(a) with{IsDemo=demos.Contains(a.Id)}).ToList(), page, pageSize, total);
    }
    public Task<Page<AppDto>> List(Guid publisherId, string? search, int page, int pageSize, CancellationToken ct) => Page(db.Apps.AsNoTracking().Where(a => a.PublisherId == publisherId), search, page, pageSize, ct);
    public Task<Page<AppDto>> Catalog(string? search, int page, int pageSize, CancellationToken ct) => Page(db.Apps.AsNoTracking().Where(a => a.State == AppState.Published && db.StoreReleases.Any(r=>r.AppId==a.Id && r.RetiredAt==null && (!r.IsDemo || (environment!=null && environment.IsDevelopment())))), search, page, pageSize, ct);
    public async Task<AppDto> Get(Guid publisherId, Guid id, CancellationToken ct) => Map(await Find(publisherId, id, ct));
    private async Task<StoreApp> Find(Guid publisherId, Guid id, CancellationToken ct) => await db.Apps.SingleOrDefaultAsync(a => a.Id == id && a.PublisherId == publisherId, ct) ?? throw new AppException("app_not_found", "برنامه پیدا نشد.", 404);

    public async Task<AppDto> Create(Guid actor, Guid publisherId, AppPlatform platform, string identity, string title, string summary, string category, CancellationToken ct)
    {
        var app = StoreApp.Create(publisherId, platform, identity, title, summary, category);
        db.Apps.Add(app); Record(actor, app, "app.created");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 }) { throw new AppException("identity_exists", "شناسه برنامه قبلاً ثبت شده است.", 409); }
        return Map(app);
    }

    public async Task<AppDto> Edit(Guid actor, Guid publisherId, Guid id, string version, string title, string summary, string description, string category, CancellationToken ct)
    {
        var app = await Find(publisherId, id, ct);
        byte[] expected;
        try { expected = Convert.FromBase64String(version); } catch (FormatException) { throw new AppException("invalid_version", "نسخه ویرایش نامعتبر است.", 422); }
        if (!app.Version.SequenceEqual(expected)) throw new AppException("version_conflict", "برنامه تغییر کرده است؛ صفحه را تازه‌سازی کنید.", 409);
        db.Entry(app).Property(a => a.Version).OriginalValue = expected;
        app.Edit(title, summary, description, category); Record(actor, app, "app.updated");
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new AppException("version_conflict", "برنامه هم‌زمان ویرایش شده است.", 409); }
        return Map(app);
    }

    public async Task<DashboardDto> Dashboard(Guid publisherId, CancellationToken ct)
    {
        var counts = await db.Apps.AsNoTracking().Where(a => a.PublisherId == publisherId).GroupBy(a => a.State).Select(g => new { State = g.Key, Count = g.Count() }).ToListAsync(ct);
        return new(counts.Sum(x => x.Count), counts.Where(x => x.State == AppState.Draft).Sum(x => x.Count), counts.Where(x => x.State == AppState.Published).Sum(x => x.Count), counts.Where(x => x.State == AppState.InReview).Sum(x => x.Count));
    }
    private void Record(Guid actor, StoreApp app, string action)
    {
        db.AuditRecords.Add(new AuditRecord { PublisherId = app.PublisherId, ActorId = actor, Action = action, ResourceId = app.Id });
        db.Outbox.Add(new OutboxMessage { Type = action, Payload = JsonSerializer.Serialize(new { app.Id, app.PublisherId }) });
    }
}
