namespace Apazone.Domain.Distribution;

// Release metadata is immutable after publication; retirement preserves its history.
public sealed class StoreRelease
{
 public Guid Id { get; set; }=Guid.NewGuid();
 public Guid AppId { get; set; }
 public Guid? ArtifactId { get; set; }
 public bool IsDemo { get; set; }
 public string VersionName { get; set; }="";
 public string DownloadUrl { get; set; }="";
 public string SourceName { get; set; }="";
 public string SourcePage { get; set; }="";
 public string OriginalDeveloper { get; set; }="";
 public string License { get; set; }="";
 public string Sha256 { get; set; }="";
 public long SizeBytes { get; set; }
 public string ReviewNotes { get; set; }="";
 public Guid PublishedBy { get; set; }
 public DateTime PublishedAt { get; set; }=DateTime.UtcNow;
 public DateTime? RetiredAt { get; set; }
 public long DownloadRequests { get; set; }
}
public sealed class StoreArtifact
{
 public Guid Id { get; set; }=Guid.NewGuid();
 public string StorageKey { get; set; }="";
 public string FileName { get; set; }="";
 public string ContentType { get; set; }="application/octet-stream";
 public string Sha256 { get; set; }="";
 public long SizeBytes { get; set; }
 public bool IsDemo { get; set; }
 public Guid UploadedBy { get; set; }
 public DateTime UploadedAt { get; set; }=DateTime.UtcNow;
}