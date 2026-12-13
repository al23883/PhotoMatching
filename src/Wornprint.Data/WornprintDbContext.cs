using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;

namespace Wornprint.Data;

public class WornprintDbContext(DbContextOptions<WornprintDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<LookupValue> Lookups => Set<LookupValue>();
    public DbSet<Shirt> Shirts => Set<Shirt>();
    public DbSet<ShirtImage> ShirtImages => Set<ShirtImage>();
    public DbSet<ShirtFeature> ShirtFeatures => Set<ShirtFeature>();
    public DbSet<ShirtGrading> ShirtGradings => Set<ShirtGrading>();
    public DbSet<ShirtReport> ShirtReports => Set<ShirtReport>();
    public DbSet<ShirtReportIssue> ShirtReportIssues => Set<ShirtReportIssue>();
    public DbSet<ImageLibrary> Libraries => Set<ImageLibrary>();
    public DbSet<SourceImage> SourceImages => Set<SourceImage>();
    public DbSet<InvestigationRun> Runs => Set<InvestigationRun>();
    public DbSet<Sighting> Sightings => Set<Sighting>();
    public DbSet<Comparison> Comparisons => Set<Comparison>();
    public DbSet<FeatureFinding> FeatureFindings => Set<FeatureFinding>();
    public DbSet<ImageScan> ImageScans => Set<ImageScan>();
    public DbSet<UserSignature> Signatures => Set<UserSignature>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyMember> CompanyMembers => Set<CompanyMember>();
    public DbSet<AiLog> AiLogs => Set<AiLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder b)
    {
        // Enums stored as readable strings so the database can be queried by hand.
        b.Properties<FingerprintStatus>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<ShirtView>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<FeatureCategory>().HaveConversion<string>().HaveMaxLength(30);
        b.Properties<Permanence>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<LibraryKind>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<RunStatus>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<MatchVerdict>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<ReviewStatus>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<FindingResult>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<CompanyRole>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Company>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.LegalName).HasMaxLength(200);
            e.Property(x => x.Tagline).HasMaxLength(200);
            e.Property(x => x.RegistrationNumber).HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Phone).HasMaxLength(50);
            e.Property(x => x.Website).HasMaxLength(200);
            e.Property(x => x.Address).HasMaxLength(500);
            e.Property(x => x.PrimaryColor).HasMaxLength(9);
            e.Property(x => x.SecondaryColor).HasMaxLength(9);
            e.Property(x => x.LogoContentType).HasMaxLength(50);
            e.Property(x => x.ClaudeApiKeyProtected).HasMaxLength(2000);
            e.Property(x => x.ClaudeApiKeyHint).HasMaxLength(20);
        });

        b.Entity<CompanyMember>(e =>
        {
            e.HasKey(x => new { x.CompanyId, x.UserId });
            e.Property(x => x.UserId).HasMaxLength(450);
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Company).WithMany(x => x.Members).HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany(x => x.Companies).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<UserSignature>(e =>
        {
            e.Property(x => x.OwnerId).HasMaxLength(450).IsRequired();
            e.HasIndex(x => x.OwnerId);
            e.Property(x => x.Label).HasMaxLength(100).IsRequired();
            e.Property(x => x.SignerName).HasMaxLength(150);
            e.Property(x => x.SignerRole).HasMaxLength(150);
            e.Property(x => x.ContentType).HasMaxLength(50);
            e.HasOne(x => x.Owner).WithMany(x => x.Signatures).HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<LookupValue>(e =>
        {
            e.Property(x => x.Value).HasMaxLength(120).IsRequired();
            e.Property(x => x.Color1).HasMaxLength(9);
            e.Property(x => x.Color2).HasMaxLength(9);
            e.HasIndex(x => new { x.Kind, x.Value }).IsUnique();
        });

        b.Entity<ShirtReport>(e =>
        {
            e.HasIndex(x => x.ShirtId).IsUnique();
            e.HasIndex(x => x.Reference).IsUnique();
            e.HasIndex(x => x.CompanyId);
            e.HasOne(x => x.Shirt).WithMany().HasForeignKey(x => x.ShirtId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Reference).HasMaxLength(40);
            e.Property(x => x.SignerName).HasMaxLength(200);
            e.Property(x => x.SignerRole).HasMaxLength(200);
            e.Property(x => x.IssuedById).HasMaxLength(450);
            e.Property(x => x.SignatureContentType).HasMaxLength(60);
            e.Property(x => x.ReviewNote).HasMaxLength(2000);
        });

        b.Entity<ShirtReportIssue>(e =>
        {
            e.HasIndex(x => new { x.ShirtReportId, x.Issue }).IsUnique();
            e.HasOne(x => x.Report).WithMany(r => r.Issues).HasForeignKey(x => x.ShirtReportId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Headline).HasMaxLength(200);
            e.Property(x => x.SignerName).HasMaxLength(200);
            e.Property(x => x.SignerRole).HasMaxLength(200);
            e.Property(x => x.IssuedById).HasMaxLength(450);
            e.Property(x => x.ReviewNote).HasMaxLength(2000);
        });

        b.Entity<ShirtGrading>(e =>
        {
            e.HasIndex(x => x.ShirtId).IsUnique();
            e.HasOne(x => x.Shirt).WithMany().HasForeignKey(x => x.ShirtId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.UpdatedBy).HasMaxLength(300);
        });

        b.Entity<Shirt>(e =>
        {
            e.Property(x => x.OwnerId).HasMaxLength(450);
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.CompanyId);
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Club).HasMaxLength(100);
            e.Property(x => x.Season).HasMaxLength(20);
            e.Property(x => x.KitType).HasMaxLength(40);
            e.Property(x => x.Manufacturer).HasMaxLength(60);
            e.Property(x => x.PlayerName).HasMaxLength(100);
            e.Property(x => x.SquadNumber).HasMaxLength(10);
            e.Property(x => x.NameOnBack).HasMaxLength(60);
            e.Property(x => x.ObservedKit).HasMaxLength(300);
            e.Property(x => x.LandmarksJson).HasMaxLength(300);
            e.Property(x => x.SleeveLength).HasMaxLength(20);
            e.Property(x => x.MatchOn).HasMaxLength(200);
        });

        b.Entity<ShirtImage>(e =>
        {
            e.Property(x => x.FilePath).HasMaxLength(500);
            e.Property(x => x.OriginalFileName).HasMaxLength(260);
            e.HasOne(x => x.Shirt).WithMany(x => x.Images).HasForeignKey(x => x.ShirtId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ShirtFeature>(e =>
        {
            e.Property(x => x.Region).HasMaxLength(300);
            e.Property(x => x.BestViews).HasMaxLength(100);
            e.Property(x => x.RefBox).HasMaxLength(40);
            e.HasOne(x => x.Shirt).WithMany(x => x.Features).HasForeignKey(x => x.ShirtId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ImageLibrary>(e =>
        {
            e.Property(x => x.OwnerId).HasMaxLength(450);
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.CompanyId);
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Location).HasMaxLength(500);
        });

        b.Entity<SourceImage>(e =>
        {
            e.Property(x => x.ExternalKey).HasMaxLength(400);
            e.Property(x => x.FilePath).HasMaxLength(600);
            e.Property(x => x.ContentHash).HasMaxLength(64);
            e.Property(x => x.EventName).HasMaxLength(300);
            e.Property(x => x.Credit).HasMaxLength(200);
            e.Property(x => x.Url).HasMaxLength(1000);
            e.HasIndex(x => new { x.LibraryId, x.ExternalKey }).IsUnique();
            e.HasIndex(x => x.ContentHash);
            e.HasOne(x => x.Library).WithMany(x => x.Images).HasForeignKey(x => x.LibraryId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<InvestigationRun>(e =>
        {
            e.Property(x => x.OwnerId).HasMaxLength(450);
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.CompanyId);
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.StatusMessage).HasMaxLength(500);
            e.Property(x => x.Model).HasMaxLength(100);
            e.HasOne(x => x.Shirt).WithMany().HasForeignKey(x => x.ShirtId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Library).WithMany().HasForeignKey(x => x.LibraryId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.ScanKey).HasMaxLength(64);
            e.Property(x => x.CostUsd).HasPrecision(12, 4);
            e.Property(x => x.CostCapUsd).HasPrecision(12, 4);
            e.Property(x => x.CompareKey).HasMaxLength(64);
            e.HasIndex(x => new { x.ShirtId, x.ScanKey });
        });

        b.Entity<ImageScan>(e =>
        {
            e.Property(x => x.Error).HasMaxLength(500);
            e.Property(x => x.ContentHash).HasMaxLength(64);
            e.HasIndex(x => new { x.RunId, x.SourceImageId }).IsUnique();
            e.HasIndex(x => x.ContentHash);
            e.HasOne(x => x.Run).WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade);
            // NoAction for the same reason as Sighting.SourceImage: avoids a second cascade path from the library.
            e.HasOne(x => x.SourceImage).WithMany().HasForeignKey(x => x.SourceImageId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Sighting>(e =>
        {
            e.Property(x => x.PositionInFrame).HasMaxLength(300);
            e.Property(x => x.KitDescription).HasMaxLength(300);
            e.Property(x => x.SquadNumber).HasMaxLength(10);
            e.Property(x => x.NameOnBack).HasMaxLength(60);
            e.Property(x => x.ViewAngle).HasMaxLength(30);
            e.Property(x => x.KitMatchesTarget).HasMaxLength(20);
            e.Property(x => x.IdentityMatchesTarget).HasMaxLength(20);
            e.Property(x => x.ShirtBox).HasMaxLength(40);
            e.Property(x => x.Prescreen).HasMaxLength(20);
            e.Property(x => x.PrescreenReason).HasMaxLength(300);
            e.Property(x => x.LandmarksJson).HasMaxLength(300);
            e.Property(x => x.SleeveLength).HasMaxLength(20);
            e.HasOne(x => x.Run).WithMany(x => x.Sightings).HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade);
            // NoAction avoids a second cascade path (library -> images -> sightings); runs are deleted first.
            e.HasOne(x => x.SourceImage).WithMany().HasForeignKey(x => x.SourceImageId).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Comparison>(e =>
        {
            e.Property(x => x.ModelConfidence).HasMaxLength(20);
            e.Property(x => x.ReferenceSleeveLength).HasMaxLength(20);
            e.Property(x => x.ObservedSleeveLength).HasMaxLength(20);
            e.HasIndex(x => x.SightingId).IsUnique();
            e.HasOne(x => x.Sighting).WithOne(x => x.Comparison).HasForeignKey<Comparison>(x => x.SightingId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<FeatureFinding>(e =>
        {
            e.Property(x => x.Certainty).HasMaxLength(20);
            e.Property(x => x.MatchBox).HasMaxLength(40);
            e.Property(x => x.ExaminerAnswer).HasConversion<string>().HasMaxLength(10);
            e.HasOne(x => x.Comparison).WithMany(x => x.Findings).HasForeignKey(x => x.ComparisonId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ShirtFeature).WithMany().HasForeignKey(x => x.ShirtFeatureId).OnDelete(DeleteBehavior.NoAction);
        });

        // Every AI request and response. The trace ids are indexed but are not foreign keys, so the log is kept
        // when a shirt or run is deleted (and writing a row never waits on, or fails because of, the rows it names).
        b.Entity<AiLog>(e =>
        {
            e.Property(x => x.Stage).HasMaxLength(30);
            e.Property(x => x.Model).HasMaxLength(100);
            e.Property(x => x.Kind).HasMaxLength(10);
            e.Property(x => x.ItemId).HasMaxLength(100);
            e.Property(x => x.BatchId).HasMaxLength(100);
            e.Property(x => x.MessageId).HasMaxLength(100);
            e.Property(x => x.StopReason).HasMaxLength(30);
            e.Property(x => x.Error).HasMaxLength(2000);
            e.Property(x => x.CostUsd).HasPrecision(12, 6);
            e.HasIndex(x => x.CallId);
            e.HasIndex(x => x.StartedUtc);
            e.HasIndex(x => x.ShirtId);
            e.HasIndex(x => new { x.RunId, x.Stage });
            e.HasIndex(x => x.SourceImageId);
            e.HasIndex(x => x.SightingId);
            e.HasIndex(x => x.ComparisonId);
        });
    }
}
