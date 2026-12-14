using Apazone.Application.Abstractions;
using Apazone.Application.Admin;
using Apazone.Domain.Apps;
using MediatR;
namespace Apazone.Application.Distribution;
public sealed record ExternalAppInput(AppPlatform Platform,string Identity,string Title,string Summary,string Description,string Category,string VersionName,string DownloadUrl,string SourceName,string SourcePage,string OriginalDeveloper,string License,string Sha256,long SizeBytes,string Reason,Guid? ArtifactId=null);
public sealed record ReleaseDto(Guid Id,string VersionName,string SourceName,string SourcePage,string OriginalDeveloper,string License,string Sha256,long SizeBytes,string DownloadHost,DateTime PublishedAt,long DownloadRequests,bool IsDemo,bool HostedLocally,string FileName);
public sealed record StoreDetailDto(AppDto App,string Publisher,ReleaseDto Release,Guid? ArtifactId=null,string? DownloadUrl=null);
public interface IDistributionRepository
{
 Task<StoreDetailDto> Details(Guid id,bool admin,CancellationToken ct);
 Task<StoreDetailDto> Publish(Guid? id,ExternalAppInput input,string? version,string key,CancellationToken ct);
 Task Revoke(Guid id,string version,string reason,string key,CancellationToken ct);
 Task<DownloadTarget> Download(Guid id,CancellationToken ct);
}
public sealed record StoreDetails(Guid Id):IRequest<StoreDetailDto>;
public sealed record AdminStoreDetails(Guid Id):IRequest<StoreDetailDto>,IAdminRequest{public string Permission=>AdminPermissions.AppsRead;public bool Write=>false;}
public sealed record PublishExternalApp(Guid? Id,ExternalAppInput Input,string? Version,string Key):IRequest<StoreDetailDto>,IAdminRequest{public string Permission=>AdminPermissions.AppsWrite;public bool Write=>true;}
public sealed record RevokeStoreApp(Guid Id,string Version,string Reason,string Key):IRequest<bool>,IAdminRequest{public string Permission=>AdminPermissions.AppsWrite;public bool Write=>true;}
public sealed record DownloadApp(Guid Id):IRequest<DownloadTarget>;
public sealed class DistributionHandlers(IDistributionRepository repository):IRequestHandler<StoreDetails,StoreDetailDto>,IRequestHandler<AdminStoreDetails,StoreDetailDto>,IRequestHandler<PublishExternalApp,StoreDetailDto>,IRequestHandler<RevokeStoreApp,bool>,IRequestHandler<DownloadApp,DownloadTarget>
{
 public Task<StoreDetailDto> Handle(StoreDetails r,CancellationToken ct)=>repository.Details(r.Id,false,ct);
 public Task<StoreDetailDto> Handle(AdminStoreDetails r,CancellationToken ct)=>repository.Details(r.Id,true,ct);
 public Task<StoreDetailDto> Handle(PublishExternalApp r,CancellationToken ct)=>repository.Publish(r.Id,r.Input,r.Version,r.Key,ct);
 public async Task<bool> Handle(RevokeStoreApp r,CancellationToken ct){await repository.Revoke(r.Id,r.Version,r.Reason,r.Key,ct);return true;}
 public Task<DownloadTarget> Handle(DownloadApp r,CancellationToken ct)=>repository.Download(r.Id,ct);
}public sealed record ArtifactDto(Guid Id,string FileName,string ContentType,string Sha256,long SizeBytes,bool IsDemo);
public sealed record DownloadTarget(string? ExternalUrl,string? PhysicalPath,string FileName,string ContentType,string Sha256="");
public interface IArtifactStorage
{
 Task<ArtifactDto> Upload(Stream source,string fileName,bool demo,Guid actor,CancellationToken ct);
 string PathFor(string storageKey);
}