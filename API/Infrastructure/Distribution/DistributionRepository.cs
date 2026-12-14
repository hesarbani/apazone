using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Apazone.Application.Abstractions;
using Apazone.Application.Admin;
using Apazone.Application.Distribution;
using Apazone.Domain.Apps;
using Apazone.Domain.Distribution;
using Apazone.Domain.Operations;
using Apazone.Domain.Publishers;
using Apazone.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
namespace Apazone.Infrastructure.Distribution;
public sealed class DistributionRepository(ApazoneDbContext db,IAdminSession session,IAdminAccess access,IArtifactStorage storage,IConfiguration config,IHostEnvironment environment):IDistributionRepository
{
 private static AppException Missing()=>new("app_not_found","برنامه یا نسخه دانلود در دسترس نیست.",404);
 private static AppDto Map(StoreApp a)=>new(a.Id,a.Platform,a.Identity,a.Title,a.Summary,a.Description,a.Category,a.State,DateTime.SpecifyKind(a.UpdatedAt,DateTimeKind.Utc),Convert.ToBase64String(a.Version));
 private string Url(string value,bool download)
 {
  if(!Uri.TryCreate(value,UriKind.Absolute,out var uri)||uri.Scheme!="https"||!uri.IsDefaultPort||!string.IsNullOrEmpty(uri.UserInfo)||uri.HostNameType!=UriHostNameType.Dns||!uri.Host.Contains('.')||uri.Host.EndsWith(".local",StringComparison.OrdinalIgnoreCase)||uri.Host.EndsWith(".localhost",StringComparison.OrdinalIgnoreCase))throw new AppException("invalid_url","لینک HTTPS معتبر با دامنه عمومی لازم است.",422);
  if(download&&!(config.GetSection("Distribution:AllowedDownloadHosts").Get<string[]>()??[]).Contains(uri.IdnHost,StringComparer.OrdinalIgnoreCase))throw new AppException("source_not_allowed","دامنه دانلود در منابع مجاز سرور نیست؛ ابتدا منبع را در تنظیمات سرور تأیید کنید.",422);
  return uri.AbsoluteUri;
 }
 public async Task<StoreDetailDto> Details(Guid id,bool admin,CancellationToken ct)
 {
  var app=await db.Apps.AsNoTracking().SingleOrDefaultAsync(a=>a.Id==id,ct)??throw Missing();if(!admin&&app.State!=AppState.Published)throw Missing();
  var release=await db.StoreReleases.AsNoTracking().Where(r=>r.AppId==id&&(admin||r.RetiredAt==null)).OrderByDescending(r=>r.PublishedAt).ThenByDescending(r=>r.Id).FirstOrDefaultAsync(ct);
  if(release==null){if(!admin)throw Missing();var owner=await db.Publishers.Where(p=>p.Id==app.PublisherId).Select(p=>p.Name).SingleAsync(ct);return new(Map(app),owner,new(Guid.Empty,"","","","","","",0,"",DateTime.SpecifyKind(app.UpdatedAt,DateTimeKind.Utc),0,false,false,""));}
  if(!admin&&release.IsDemo&&!environment.IsDevelopment())throw Missing();var artifact=release.ArtifactId.HasValue?await db.StoreArtifacts.AsNoTracking().SingleAsync(a=>a.Id==release.ArtifactId,ct):null;
  var publisher=await db.Publishers.Where(p=>p.Id==app.PublisherId).Select(p=>p.Name).SingleAsync(ct);
  return new(Map(app),publisher,new(release.Id,release.VersionName,release.SourceName,release.SourcePage,release.OriginalDeveloper,release.License,release.Sha256,release.SizeBytes,artifact==null?new Uri(release.DownloadUrl).Host:"آپازون",DateTime.SpecifyKind(release.PublishedAt,DateTimeKind.Utc),release.DownloadRequests,release.IsDemo,artifact!=null,artifact?.FileName??Path.GetFileName(new Uri(release.DownloadUrl).AbsolutePath)),admin?release.ArtifactId:null,admin?release.DownloadUrl:null);
 }
 private async Task<T> Mutation<T>(string action,string key,string reason,object payload,Func<Task<T>> mutate,CancellationToken ct)
 {
  if(!Guid.TryParse(key,out _)||reason.Trim().Length is <5 or >1000)throw new AppException("invalid_operation","شناسه یکتای عملیات و دلیل معتبر لازم است.",422);
  await access.Demand(AdminPermissions.AppsWrite,true,ct);await using var transaction=await db.Database.BeginTransactionAsync(ct);
  await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r=sp_getapplock @Resource='Apazone.Store.Publish',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51001,'Store publication lock timeout',1;",ct);await access.Demand(AdminPermissions.AppsWrite,true,ct);
  var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new{action,reason,payload}))));var previous=await db.AdminOperations.SingleOrDefaultAsync(x=>x.ActorId==session.UserId&&x.Key==key,ct);
  if(previous!=null){if(previous.Operation!=action||previous.RequestHash!=hash)throw new AppException("idempotency_conflict","شناسه عملیات با اطلاعات متفاوت قبلاً استفاده شده است.",409);return JsonSerializer.Deserialize<T>(previous.Result)!;}
  T result;try{result=await mutate();}catch(DbUpdateException e)when(e.InnerException is SqlException{Number:2601 or 2627}){throw new AppException("identity_exists","شناسه برنامه یا نسخه فعال تکراری است.",409);}
  db.AdminOperations.Add(new AdminOperation{ActorId=session.UserId,Key=key,Operation=action,RequestHash=hash,Result=JsonSerializer.Serialize(result)});await db.SaveChangesAsync(ct);await transaction.CommitAsync(ct);return result;
 }
 private async Task<StoreApp> Target(Guid id,string? version,CancellationToken ct)
 {var app=await db.Apps.SingleOrDefaultAsync(a=>a.Id==id,ct)??throw Missing();if(string.IsNullOrEmpty(version))throw new AppException("version_required","نسخه ویرایش If-Match لازم است.",428);if(Convert.ToBase64String(app.Version)!=version)throw new AppException("version_conflict","اطلاعات برنامه تغییر کرده؛ دوباره بارگذاری کنید.",409);return app;}
 public Task<StoreDetailDto> Publish(Guid? id,ExternalAppInput input,string? version,string key,CancellationToken ct)=>Mutation("app.published",key,input.Reason,new{id,input,version},async()=>
 {
  if(string.IsNullOrWhiteSpace(input.VersionName)||input.VersionName.Length>80||string.IsNullOrWhiteSpace(input.SourceName)||input.SourceName.Length>100||string.IsNullOrWhiteSpace(input.OriginalDeveloper)||input.OriginalDeveloper.Length>120||string.IsNullOrWhiteSpace(input.License)||input.License.Length>100)throw new AppException("invalid_release","نسخه، منبع، سازنده و مجوز معتبر لازم است.",422);
  StoreArtifact? artifact=null;var download="";var sha=input.Sha256.ToLowerInvariant();var size=input.SizeBytes;var sourcePage=string.IsNullOrWhiteSpace(input.SourcePage)?"":Url(input.SourcePage,false);
  if(input.ArtifactId.HasValue){artifact=await db.StoreArtifacts.SingleOrDefaultAsync(a=>a.Id==input.ArtifactId,ct)??throw new AppException("artifact_not_found","فایل آپلودشده پیدا نشد.",422);if(artifact.IsDemo&&!environment.IsDevelopment())throw new AppException("demo_disabled","انتشار نمونه در production مجاز نیست.",422);if(!File.Exists(storage.PathFor(artifact.StorageKey)))throw new AppException("artifact_missing","فایل ذخیره‌شده در دسترس نیست.",409);sha=artifact.Sha256;size=artifact.SizeBytes;}
  else{download=Url(input.DownloadUrl,true);if(string.IsNullOrEmpty(sourcePage))throw new AppException("source_required","صفحه منبع لازم است.",422);if(!System.Text.RegularExpressions.Regex.IsMatch(sha,"^[a-f0-9]{64}$")||size is <1 or >8589934592)throw new AppException("invalid_release","حجم و SHA-256 معتبر فایل لازم است.",422);}
  StoreApp app;
  if(id.HasValue){app=await Target(id.Value,version,ct);if(app.Identity!=input.Identity.Trim()||app.Platform!=input.Platform)throw new AppException("identity_immutable","پلتفرم و شناسه برنامه قابل تغییر نیستند.",422);}
  else{if(await db.Apps.AnyAsync(a=>a.Identity==input.Identity.Trim()&&a.Platform==input.Platform,ct))throw new AppException("identity_exists","این برنامه قبلاً ثبت شده؛ نسخه جدید را در همان برنامه منتشر کنید.",409);var publisher=await db.Publishers.FirstOrDefaultAsync(p=>p.Name=="گزیدهٔ آپازون"&&db.Memberships.Any(m=>m.PublisherId==p.Id&&m.UserId==session.UserId&&m.Role==PublisherRole.Owner),ct);if(publisher==null){publisher=Publisher.Create("گزیدهٔ آپازون");db.Publishers.Add(publisher);db.Memberships.Add(new Membership{PublisherId=publisher.Id,UserId=session.UserId,Role=PublisherRole.Owner});}app=StoreApp.Create(publisher.Id,input.Platform,input.Identity,input.Title,input.Summary,input.Category);db.Apps.Add(app);}
  var old=await db.StoreReleases.Where(r=>r.AppId==app.Id&&r.RetiredAt==null).ToListAsync(ct);foreach(var release in old)release.RetiredAt=DateTime.UtcNow;await db.SaveChangesAsync(ct);
  app.PublishExternal(input.Title,input.Summary,input.Description,input.Category);var added=new StoreRelease{AppId=app.Id,ArtifactId=artifact?.Id,IsDemo=artifact?.IsDemo??false,VersionName=input.VersionName.Trim(),DownloadUrl=download,SourceName=input.SourceName.Trim(),SourcePage=sourcePage,OriginalDeveloper=input.OriginalDeveloper.Trim(),License=input.License.Trim(),Sha256=sha,SizeBytes=size,ReviewNotes=input.Reason.Trim(),PublishedBy=session.UserId};db.StoreReleases.Add(added);Record(app,"app.published",input.Reason,new{ReleaseId=added.Id,Source=added.SourceName,ExternalHost=artifact==null?new Uri(download).Host:null,added.Sha256,added.IsDemo});await db.SaveChangesAsync(ct);return await Details(app.Id,true,ct);
 },ct);
 public async Task Revoke(Guid id,string version,string reason,string key,CancellationToken ct)=>await Mutation("app.revoked",key,reason,new{id,version},async()=>{var app=await Target(id,version,ct);app.Revoke();foreach(var release in await db.StoreReleases.Where(r=>r.AppId==id&&r.RetiredAt==null).ToListAsync(ct))release.RetiredAt=DateTime.UtcNow;Record(app,"app.revoked",reason,new{Revoked=true});await db.SaveChangesAsync(ct);return true;},ct);
 private void Record(StoreApp app,string action,string reason,object changes){db.AdminAudit.Add(new AdminAuditRecord{ActorId=session.UserId,TargetId=app.Id,Action=action,Reason=reason.Trim(),Changes=JsonSerializer.Serialize(changes),TraceId=session.TraceId});db.AuditRecords.Add(new AuditRecord{PublisherId=app.PublisherId,ActorId=session.UserId,Action=action,ResourceId=app.Id});db.Outbox.Add(new OutboxMessage{Type=action,Payload=JsonSerializer.Serialize(new{app.Id,app.PublisherId})});}
 public async Task<DownloadTarget> Download(Guid id,CancellationToken ct)
 {
  // Hold a shared publication lock until the download target is authorized and counted.
  await using var tx=await db.Database.BeginTransactionAsync(ct);await db.Database.ExecuteSqlRawAsync("DECLARE @r int; EXEC @r=sp_getapplock @Resource='Apazone.Store.Publish',@LockMode='Shared',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51001,'Download lock timeout',1;",ct);
  var release=await (from r in db.StoreReleases.AsNoTracking() join a in db.Apps on r.AppId equals a.Id where a.Id==id&&a.State==AppState.Published&&r.RetiredAt==null select r).SingleOrDefaultAsync(ct)??throw Missing();if(release.IsDemo&&!environment.IsDevelopment())throw Missing();DownloadTarget result;
  if(release.ArtifactId.HasValue){var artifact=await db.StoreArtifacts.AsNoTracking().SingleAsync(a=>a.Id==release.ArtifactId,ct);var path=storage.PathFor(artifact.StorageKey);if(!File.Exists(path))throw new AppException("download_unavailable","فایل موقتاً در دسترس نیست.",503);result=new(null,path,artifact.FileName,artifact.ContentType,artifact.Sha256);}
  else result=new(Url(release.DownloadUrl,true),null,"","application/octet-stream");
  await db.StoreReleases.Where(r=>r.Id==release.Id).ExecuteUpdateAsync(s=>s.SetProperty(r=>r.DownloadRequests,r=>r.DownloadRequests+1),ct);await tx.CommitAsync(ct);return result;
 }
}