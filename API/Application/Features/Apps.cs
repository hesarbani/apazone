using Apazone.Application.Abstractions;
using Apazone.Domain.Apps;
using MediatR;

namespace Apazone.Application.Features;

public interface IPublisherRequest { Guid PublisherId { get; } bool Write { get; } }
public sealed record ListApps(Guid PublisherId, string? Search, int Page = 1, int PageSize = 20) : IRequest<Page<AppDto>>, IPublisherRequest { public bool Write => false; }
public sealed record GetApp(Guid PublisherId, Guid Id) : IRequest<AppDto>, IPublisherRequest { public bool Write => false; }
public sealed record CreateApp(Guid PublisherId, AppPlatform Platform, string Identity, string Title, string Summary, string Category) : IRequest<AppDto>, IPublisherRequest { public bool Write => true; }
public sealed record EditApp(Guid PublisherId, Guid Id, string Version, string Title, string Summary, string Description, string Category) : IRequest<AppDto>, IPublisherRequest { public bool Write => true; }
public sealed record GetDashboard(Guid PublisherId) : IRequest<DashboardDto>, IPublisherRequest { public bool Write => false; }
public sealed record GetCatalog(string? Search, int Page = 1, int PageSize = 20) : IRequest<Page<AppDto>>;

public sealed class PublisherAuthorization<TRequest, TResponse>(ICurrentUser user, IPublisherRepository publishers) : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (request is IPublisherRequest scoped) await publishers.RequireRole(user.UserId, scoped.PublisherId, scoped.Write, ct);
        return await next();
    }
}
public sealed class ListAppsHandler(IAppRepository apps) : IRequestHandler<ListApps, Page<AppDto>>
{
    public Task<Page<AppDto>> Handle(ListApps r, CancellationToken ct) => apps.List(r.PublisherId, r.Search, r.Page, r.PageSize, ct);
}
public sealed class GetAppHandler(IAppRepository apps) : IRequestHandler<GetApp, AppDto>
{
    public Task<AppDto> Handle(GetApp r, CancellationToken ct) => apps.Get(r.PublisherId, r.Id, ct);
}
public sealed class CreateAppHandler(ICurrentUser user, IAppRepository apps) : IRequestHandler<CreateApp, AppDto>
{
    public Task<AppDto> Handle(CreateApp r, CancellationToken ct) => apps.Create(user.UserId, r.PublisherId, r.Platform, r.Identity, r.Title, r.Summary, r.Category, ct);
}
public sealed class EditAppHandler(ICurrentUser user, IAppRepository apps) : IRequestHandler<EditApp, AppDto>
{
    public Task<AppDto> Handle(EditApp r, CancellationToken ct) => apps.Edit(user.UserId, r.PublisherId, r.Id, r.Version, r.Title, r.Summary, r.Description, r.Category, ct);
}
public sealed class GetDashboardHandler(IAppRepository apps) : IRequestHandler<GetDashboard, DashboardDto>
{
    public Task<DashboardDto> Handle(GetDashboard r, CancellationToken ct) => apps.Dashboard(r.PublisherId, ct);
}
public sealed class GetCatalogHandler(IAppRepository apps) : IRequestHandler<GetCatalog, Page<AppDto>>
{
    public Task<Page<AppDto>> Handle(GetCatalog r, CancellationToken ct) => apps.Catalog(r.Search, r.Page, r.PageSize, ct);
}
