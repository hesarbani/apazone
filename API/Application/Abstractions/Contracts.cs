using Apazone.Domain.Apps;
using Apazone.Domain.Publishers;

namespace Apazone.Application.Abstractions;

public interface ICurrentUser { Guid UserId { get; } }
public sealed record PublisherDto(Guid Id, string Name, PublisherRole Role);
public sealed record AppDto(Guid Id, AppPlatform Platform, string Identity, string Title, string Summary, string Description, string Category, AppState State, DateTime UpdatedAt, string Version, bool IsDemo=false);
public sealed record Page<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int Total);
public sealed record DashboardDto(int TotalApps, int DraftApps, int PublishedApps, int InReviewApps);

public interface IPublisherRepository
{
    Task<IReadOnlyList<PublisherDto>> List(Guid userId, CancellationToken ct);
    Task<PublisherDto> Create(Guid userId, string name, CancellationToken ct);
    Task RequireRole(Guid userId, Guid publisherId, bool write, CancellationToken ct);
}
public interface IAppRepository
{
    Task<Page<AppDto>> List(Guid publisherId, string? search, int page, int pageSize, CancellationToken ct);
    Task<AppDto> Get(Guid publisherId, Guid id, CancellationToken ct);
    Task<AppDto> Create(Guid actor, Guid publisherId, AppPlatform platform, string identity, string title, string summary, string category, CancellationToken ct);
    Task<AppDto> Edit(Guid actor, Guid publisherId, Guid id, string version, string title, string summary, string description, string category, CancellationToken ct);
    Task<DashboardDto> Dashboard(Guid publisherId, CancellationToken ct);
    Task<Page<AppDto>> Catalog(string? search, int page, int pageSize, CancellationToken ct);
}

public sealed class AppException(string code, string message, int status) : Exception(message)
{
    public string Code { get; } = code;
    public int Status { get; } = status;
}
