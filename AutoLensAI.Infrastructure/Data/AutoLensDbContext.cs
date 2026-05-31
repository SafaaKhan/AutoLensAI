using AutoLensAI.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AutoLensAI.Infrastructure.Data;

public class AutoLensDbContext(DbContextOptions<AutoLensDbContext> options) : DbContext(options)
{
    public DbSet<InspectionSession> Sessions { get; set; }
    public DbSet<InspectedImage>    Images   { get; set; }
    public DbSet<ApiKey>            ApiKeys  { get; set; }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // ── InspectionSession ──────────────────────────────────────────
        mb.Entity<InspectionSession>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.SessionCode).IsUnique();
            e.Property(x => x.SessionCode).HasMaxLength(20).IsRequired();
            e.Property(x => x.VehicleRef).HasMaxLength(100);
            e.Property(x => x.ClientRef).HasMaxLength(100);
            e.Property(x => x.ClientIp).HasMaxLength(45);
            e.Property(x => x.VinExtracted).HasMaxLength(17);
            e.Property(x => x.PlateExtracted).HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>();
            e.HasMany(x => x.Images)
             .WithOne(x => x.Session)
             .HasForeignKey(x => x.SessionId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── InspectedImage ─────────────────────────────────────────────
        mb.Entity<InspectedImage>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Slot).HasConversion<string>();
            e.Property(x => x.Verdict).HasConversion<string>();
            e.Property(x => x.DamageSeverity).HasConversion<string>();
            e.Property(x => x.FileName).HasMaxLength(260);
            e.Property(x => x.StoragePath).HasMaxLength(500);
            e.Property(x => x.MimeType).HasMaxLength(50);
            e.Property(x => x.CameraModel).HasMaxLength(100);
            e.Property(x => x.VinNumber).HasMaxLength(17);
            e.Property(x => x.LicensePlate).HasMaxLength(20);
            e.Property(x => x.PlateCountry).HasMaxLength(50);
            e.Property(x => x.DetectedView).HasMaxLength(50);
            e.Property(x => x.VehicleMake).HasMaxLength(50);
            e.Property(x => x.VehicleModel).HasMaxLength(50);
            e.Property(x => x.VehicleColor).HasMaxLength(30);
            e.Property(x => x.DamagedAreas).HasMaxLength(500);
            e.Property(x => x.RejectionReason).HasMaxLength(300);
            e.Property(x => x.AnalysisNotes).HasMaxLength(1000);
        });

        // ── ApiKey ─────────────────────────────────────────────────────
        mb.Entity<ApiKey>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Key).IsUnique();
            e.Property(x => x.Key).HasMaxLength(60).IsRequired();
            e.Property(x => x.ClientName).HasMaxLength(100).IsRequired();
            e.Property(x => x.ClientEmail).HasMaxLength(200);
        });

        // Seed a demo API key
        mb.Entity<ApiKey>().HasData(new ApiKey
        {
            Id           = 1,
            Key          = "al_live_demo_key_12345",
            ClientName   = "Demo Client",
            ClientEmail  = "demo@autolens.ai",
            IsActive     = true,
            MonthlyLimit = 9999,
            CreatedAt    = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        });
    }
}
