using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;

namespace Veriworn.Data;

public class VeriwornDbContext(DbContextOptions<VeriwornDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<LookupValue> Lookups => Set<LookupValue>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Competition> Competitions => Set<Competition>();
    public DbSet<Manufacturer> Manufacturers => Set<Manufacturer>();
    public DbSet<KitType> KitTypes => Set<KitType>();
    public DbSet<CountryAlias> CountryAliases => Set<CountryAlias>();
    public DbSet<TeamAlias> TeamAliases => Set<TeamAlias>();
    public DbSet<CompetitionAlias> CompetitionAliases => Set<CompetitionAlias>();
    public DbSet<ManufacturerAlias> ManufacturerAliases => Set<ManufacturerAlias>();
    public DbSet<KitTypeAlias> KitTypeAliases => Set<KitTypeAlias>();
    public DbSet<Shirt> Shirts => Set<Shirt>();
    public DbSet<ShirtImage> ShirtImages => Set<ShirtImage>();
    public DbSet<ShirtFeature> ShirtFeatures => Set<ShirtFeature>();
    public DbSet<ShirtGrading> ShirtGradings => Set<ShirtGrading>();
    public DbSet<ShirtReport> ShirtReports => Set<ShirtReport>();
    public DbSet<ShirtReportIssue> ShirtReportIssues => Set<ShirtReportIssue>();
    public DbSet<ReportAuditLog> ReportAuditLogs => Set<ReportAuditLog>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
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
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<StoredFileContent> StoredFileContents => Set<StoredFileContent>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<DataSource> DataSources => Set<DataSource>();
    public DbSet<PlayerShirtSize> PlayerShirtSizes => Set<PlayerShirtSize>();
    public DbSet<ScrapeRun> ScrapeRuns => Set<ScrapeRun>();
    public DbSet<ScrapePage> ScrapePages => Set<ScrapePage>();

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
        b.Properties<StoredFileKind>().HaveConversion<string>().HaveMaxLength(30);
        b.Properties<ScrapeRunStatus>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<ScrapePageStatus>().HaveConversion<string>().HaveMaxLength(20);
        b.Properties<AuditArea>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Company>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(CompanySlug.MaxLength).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.LegalName).HasMaxLength(200);
            e.Property(x => x.Tagline).HasMaxLength(200);
            e.Property(x => x.RegistrationNumber).HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.Phone).HasMaxLength(50);
            e.Property(x => x.Website).HasMaxLength(200);
            e.Property(x => x.Address).HasMaxLength(500);
            e.Property(x => x.PrimaryColor).HasMaxLength(9);
            e.Property(x => x.SecondaryColor).HasMaxLength(9);
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.LogoFileId).OnDelete(DeleteBehavior.NoAction);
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
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Owner).WithMany(x => x.Signatures).HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<LookupValue>(e =>
        {
            e.Property(x => x.Value).HasMaxLength(120).IsRequired();
            e.Property(x => x.Color1).HasMaxLength(9);
            e.Property(x => x.Color2).HasMaxLength(9);
            e.HasIndex(x => new { x.Kind, x.Value }).IsUnique();
            // A club's or competition's country is another dropdown value; deleting a country clears it in code first.
            e.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.NoAction);
        });

        // Reference data, each kind in its own table (replacing LookupValue). Names are unique per table; the database's
        // case-insensitive collation makes "Arsenal" and "arsenal" the same. Accents and spacing are matched in code
        // (ReferenceMatcher), which also checks each table's aliases.
        b.Entity<Country>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.IsoCode).HasMaxLength(3);
            e.HasMany(x => x.Aliases).WithOne().HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Team>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Color1).HasMaxLength(9);
            e.Property(x => x.Color2).HasMaxLength(9);
            e.HasIndex(x => x.CountryId);
            // A country in use can't be deleted until its teams are moved or cleared.
            e.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Aliases).WithOne().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Competition>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.HasIndex(x => x.CountryId);
            e.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Aliases).WithOne().HasForeignKey(x => x.CompetitionId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Manufacturer>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.HasMany(x => x.Aliases).WithOne().HasForeignKey(x => x.ManufacturerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<KitType>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.HasMany(x => x.Aliases).WithOne().HasForeignKey(x => x.KitTypeId).OnDelete(DeleteBehavior.Cascade);
        });

        // An alias is unique within its table, so a name can't point at two values of the same kind.
        b.Entity<CountryAlias>(e => { e.HasKey(x => x.AliasId); e.Property(x => x.Name).HasMaxLength(120).IsRequired(); e.HasIndex(x => x.Name).IsUnique(); });
        b.Entity<TeamAlias>(e => { e.HasKey(x => x.AliasId); e.Property(x => x.Name).HasMaxLength(120).IsRequired(); e.HasIndex(x => x.Name).IsUnique(); });
        b.Entity<CompetitionAlias>(e => { e.HasKey(x => x.AliasId); e.Property(x => x.Name).HasMaxLength(120).IsRequired(); e.HasIndex(x => x.Name).IsUnique(); });
        b.Entity<ManufacturerAlias>(e => { e.HasKey(x => x.AliasId); e.Property(x => x.Name).HasMaxLength(120).IsRequired(); e.HasIndex(x => x.Name).IsUnique(); });
        b.Entity<KitTypeAlias>(e => { e.HasKey(x => x.AliasId); e.Property(x => x.Name).HasMaxLength(120).IsRequired(); e.HasIndex(x => x.Name).IsUnique(); });

        // Player shirt sizes, filled by the spider. Teams and competitions are dropdown values (LookupValue); players and
        // sources have their own tables. A record is unique within its source by SourceKey (the site's product id), so
        // fetching a page again updates the record instead of adding a second one.
        b.Entity<Player>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.NormalizedName).HasMaxLength(150).IsRequired();
            e.HasIndex(x => x.NormalizedName).IsUnique();
        });

        b.Entity<DataSource>(e =>
        {
            e.HasKey(x => x.SourceId);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.BaseUrl).HasMaxLength(500);
            e.Property(x => x.Notes).HasMaxLength(2000);
        });

        b.Entity<PlayerShirtSize>(e =>
        {
            e.HasKey(x => x.SizeId);
            e.Property(x => x.Size).HasMaxLength(20).IsRequired();
            e.Property(x => x.Game).HasMaxLength(300);
            e.Property(x => x.Stage).HasMaxLength(100);
            e.Property(x => x.Season).HasMaxLength(20);
            e.Property(x => x.SourceUrl).HasMaxLength(1000);
            e.Property(x => x.SourceKey).HasMaxLength(400).IsRequired();
            e.HasIndex(x => new { x.SourceId, x.SourceKey }).IsUnique();
            e.HasIndex(x => x.PlayerId);
            e.HasIndex(x => x.TeamId);
            e.HasIndex(x => x.CompetitionId);
            e.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Source).WithMany().HasForeignKey(x => x.SourceId).OnDelete(DeleteBehavior.Cascade);
            // NoAction: two paths to the same table can't both set null in SQL Server; a dropdown value in use can't be deleted.
            e.HasOne(x => x.Team).WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Competition).WithMany().HasForeignKey(x => x.CompetitionId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<ScrapeRun>().WithMany().HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.SetNull);
        });

        // The spider's runs, and its queue of pages (the checkpoint a run resumes from).
        b.Entity<ScrapeRun>(e =>
        {
            e.HasKey(x => x.RunId);
            e.Property(x => x.StartedBy).HasMaxLength(256);
            e.Property(x => x.LastError).HasMaxLength(2000);
            e.Property(x => x.StopReason).HasMaxLength(500);
            e.HasIndex(x => x.StartedUtc);
        });

        b.Entity<ScrapePage>(e =>
        {
            e.HasKey(x => x.PageId);
            e.Property(x => x.Url).HasMaxLength(450).IsRequired();
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasIndex(x => new { x.SourceId, x.Url }).IsUnique();
            e.HasIndex(x => new { x.SourceId, x.Status });
            e.HasOne<DataSource>().WithMany().HasForeignKey(x => x.SourceId).OnDelete(DeleteBehavior.Cascade);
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
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.SignatureFileId).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.ReviewNote).HasMaxLength(2000);
        });

        b.Entity<ShirtReportIssue>(e =>
        {
            e.HasIndex(x => new { x.ShirtReportId, x.Issue }).IsUnique();
            e.HasOne(x => x.Report).WithMany(r => r.Issues).HasForeignKey(x => x.ShirtReportId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.SignatureFileId).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.Headline).HasMaxLength(200);
            e.Property(x => x.SignerName).HasMaxLength(200);
            e.Property(x => x.SignerRole).HasMaxLength(200);
            e.Property(x => x.IssuedById).HasMaxLength(450);
            e.Property(x => x.ReviewNote).HasMaxLength(2000);
        });

        // No relationships on purpose: the audit log outlives what it describes.
        b.Entity<ReportAuditLog>(e =>
        {
            e.HasIndex(x => x.ShirtId);
            e.HasIndex(x => new { x.CompanyId, x.IssuedUtc });
            e.Property(x => x.Reference).HasMaxLength(40);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.UserEmail).HasMaxLength(256);
            e.Property(x => x.SignerName).HasMaxLength(200);
        });

        // No relationships here either, for the same reason.
        b.Entity<AuditEvent>(e =>
        {
            e.Property(x => x.CompanyName).HasMaxLength(200);
            e.Property(x => x.UserId).HasMaxLength(450);
            e.Property(x => x.UserName).HasMaxLength(256);
            e.Property(x => x.UserEmail).HasMaxLength(256);
            e.Property(x => x.Action).HasMaxLength(100);
            e.Property(x => x.Subject).HasMaxLength(300);
            e.Property(x => x.Outcome).HasMaxLength(300);
            e.Property(x => x.IpAddress).HasMaxLength(45);
            e.HasIndex(x => x.CreatedUtc);
            e.HasIndex(x => new { x.CompanyId, x.CreatedUtc });
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => new { x.ShirtId, x.Action });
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
            e.Property(x => x.CustomerFirstName).HasMaxLength(100);
            e.Property(x => x.CustomerSurname).HasMaxLength(100);
            e.Property(x => x.CustomerEmail).HasMaxLength(256);
            e.Property(x => x.CustomerPhone).HasMaxLength(30);
            e.Property(x => x.CustomerAddress).HasMaxLength(500);
        });

        // Every stored file: photos, documents, logos and signatures. The bytes live in StoredFileContents (one row
        // per file), so lists of files never load them. Deleting a shirt or a library deletes its files with it.
        b.Entity<StoredFile>(e =>
        {
            e.Property(x => x.FileName).HasMaxLength(400).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
            e.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
            e.Property(x => x.OwnerId).HasMaxLength(450);
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => new { x.CompanyId, x.Kind });
            e.HasIndex(x => new { x.ShirtId, x.Kind });
            e.HasIndex(x => x.LibraryId);
            e.HasIndex(x => x.OwnerId);
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Shirt>().WithMany().HasForeignKey(x => x.ShirtId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ImageLibrary>().WithMany().HasForeignKey(x => x.LibraryId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Content).WithOne().HasForeignKey<StoredFileContent>(x => x.FileId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<StoredFileContent>(e =>
        {
            e.HasKey(x => x.FileId);
            e.Property(x => x.FileId).ValueGeneratedNever();
            e.Property(x => x.Data).IsRequired();
        });

        b.Entity<ShirtImage>(e =>
        {
            e.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.NoAction);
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
            e.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.NoAction);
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
            e.Property(x => x.PoppyOnShirt).HasMaxLength(10);
            e.Property(x => x.PoppyInPhoto).HasMaxLength(10);
            e.HasIndex(x => x.SightingId).IsUnique();
            e.HasOne(x => x.Sighting).WithOne(x => x.Comparison).HasForeignKey<Comparison>(x => x.SightingId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<FeatureFinding>(e =>
        {
            e.Property(x => x.Certainty).HasMaxLength(20);
            e.Property(x => x.MatchBox).HasMaxLength(40);
            e.Property(x => x.ExaminerAnswer).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.ExaminerObservation).HasMaxLength(1000);
            e.Property(x => x.ExaminerObservationFor).HasConversion<string>().HasMaxLength(10);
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
