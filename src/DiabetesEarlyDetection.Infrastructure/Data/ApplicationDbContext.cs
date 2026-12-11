using DiabetesEarlyDetection.Core.Entities;
using DiabetesEarlyDetection.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DiabetesEarlyDetection.Infrastructure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<MeasurementRecord> MeasurementRecords => Set<MeasurementRecord>();
    public DbSet<PredictionResult> PredictionResults => Set<PredictionResult>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Patient>(e =>
        {
            e.Property(p => p.FullName).IsRequired().HasMaxLength(120);
            e.Property(p => p.NationalId).HasMaxLength(20);
            e.HasIndex(p => p.NationalId).IsUnique().HasFilter("\"NationalId\" IS NOT NULL");
        });

        builder.Entity<MeasurementRecord>(e =>
        {
            e.HasOne(m => m.Patient)
                .WithMany(p => p.Measurements)
                .HasForeignKey(m => m.PatientId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(m => m.RecordedAt);
        });

        builder.Entity<PredictionResult>(e =>
        {
            e.HasOne(r => r.MeasurementRecord)
                .WithOne(m => m.Prediction)
                .HasForeignKey<PredictionResult>(r => r.MeasurementRecordId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
