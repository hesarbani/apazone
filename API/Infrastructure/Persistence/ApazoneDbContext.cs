using Apazone.Domain.Apps;
using Apazone.Domain.Distribution;
using Apazone.Domain.Publishers;
using Apazone.Domain.Operations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Apazone.Infrastructure.Persistence;

public sealed class ApazoneUser : IdentityUser<Guid> { public bool IsDisabled { get; set; } }

public sealed class ApazoneDbContext(DbContextOptions<ApazoneDbContext> options) : IdentityDbContext<ApazoneUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<StoreArtifact> StoreArtifacts => Set<StoreArtifact>();
    public DbSet<StoreRelease> StoreReleases => Set<StoreRelease>();
    public DbSet<Publisher> Publishers => Set<Publisher>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<StoreApp> Apps => Set<StoreApp>();
    public DbSet<AuditRecord> AuditRecords => Set<AuditRecord>();
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    public DbSet<AdminAuditRecord> AdminAudit => Set<AdminAuditRecord>();
    public DbSet<AdminOperation> AdminOperations => Set<AdminOperation>();
    public DbSet<AdminMfaUse> AdminMfaUses => Set<AdminMfaUse>();
    public DbSet<AdminRecoveryCode> AdminRecoveryCodes => Set<AdminRecoveryCode>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<StoreArtifact>(e=>{e.HasKey(x=>x.Id);e.Property(x=>x.StorageKey).HasMaxLength(40);e.HasIndex(x=>x.StorageKey).IsUnique();e.Property(x=>x.FileName).HasMaxLength(200);e.Property(x=>x.ContentType).HasMaxLength(100);e.Property(x=>x.Sha256).HasMaxLength(64);});
        b.Entity<StoreRelease>(e=>{
            e.HasOne<StoreArtifact>().WithMany().HasForeignKey(x=>x.ArtifactId).OnDelete(DeleteBehavior.Restrict);
            e.HasKey(x=>x.Id);e.HasIndex(x=>x.AppId).IsUnique().HasFilter("[RetiredAt] IS NULL");
            e.Property(x=>x.VersionName).HasMaxLength(80);e.Property(x=>x.DownloadUrl).HasMaxLength(2048);e.Property(x=>x.SourceName).HasMaxLength(100);e.Property(x=>x.SourcePage).HasMaxLength(2048);e.Property(x=>x.OriginalDeveloper).HasMaxLength(120);e.Property(x=>x.License).HasMaxLength(100);e.Property(x=>x.Sha256).HasMaxLength(64);e.Property(x=>x.ReviewNotes).HasMaxLength(1000);
            e.HasOne<StoreApp>().WithMany().HasForeignKey(x=>x.AppId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<AdminAuditRecord>(e => { e.HasKey(x=>x.Id); e.Property(x=>x.Action).HasMaxLength(100); e.Property(x=>x.Reason).HasMaxLength(1000); e.Property(x=>x.TraceId).HasMaxLength(128); e.HasIndex(x=>new{x.CreatedAt,x.Id}); e.HasIndex(x=>new{x.ActorId,x.CreatedAt}); e.ToTable(t=>t.HasTrigger("TR_AdminAudit_Immutable")); });
        b.Entity<AdminOperation>(e => { e.HasKey(x=>x.Id); e.Property(x=>x.Key).HasMaxLength(100); e.Property(x=>x.Operation).HasMaxLength(100); e.Property(x=>x.RequestHash).HasMaxLength(64); e.Property(x=>x.SensitiveHash).HasMaxLength(512); e.HasIndex(x=>new{x.ActorId,x.Key}).IsUnique(); });
        b.Entity<AdminMfaUse>(e => { e.HasKey(x=>new{x.UserId,x.CodeHash}); e.Property(x=>x.CodeHash).HasMaxLength(64); e.HasIndex(x=>x.ExpiresAt); });
        b.Entity<AdminRecoveryCode>(e => { e.HasKey(x=>x.Id); e.Property(x=>x.Hash).HasMaxLength(64); e.HasIndex(x=>new{x.UserId,x.Hash}).IsUnique(); e.HasOne<ApazoneUser>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.Restrict); });
        b.Entity<Publisher>(e => { e.HasKey(x => x.Id); e.Property(x => x.Name).HasMaxLength(120); e.Property(x => x.Version).IsRowVersion(); });
        b.Entity<Membership>(e =>
        {
            e.HasKey(x => new { x.PublisherId, x.UserId });
            e.HasOne<Publisher>().WithMany().HasForeignKey(x => x.PublisherId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApazoneUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<StoreApp>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Identity).HasMaxLength(200);
            e.HasIndex(x => new { x.Platform, x.Identity }).IsUnique();
            e.HasIndex(x => new { x.PublisherId, x.State, x.CreatedAt });
            e.Property(x => x.Title).HasMaxLength(100);
            e.Property(x => x.Summary).HasMaxLength(160);
            e.Property(x => x.Description).HasMaxLength(10000);
            e.Property(x => x.Category).HasMaxLength(80);
            e.Property(x => x.Version).IsRowVersion();
            e.HasOne<Publisher>().WithMany().HasForeignKey(x => x.PublisherId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<AuditRecord>(e => { e.HasKey(x => x.Id); e.Property(x => x.Action).HasMaxLength(120); e.HasIndex(x => new { x.PublisherId, x.CreatedAt }); });
        b.Entity<OutboxMessage>(e => { e.HasKey(x => x.Id); e.Property(x => x.Type).HasMaxLength(120); e.HasIndex(x => new { x.ProcessedAt, x.CreatedAt }); });
    }
}
