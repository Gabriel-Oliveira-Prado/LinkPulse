using LinkPulse.Server.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace LinkPulse.Server.Data;

public class LinkPulseDbContext : DbContext
{
    public LinkPulseDbContext(DbContextOptions<LinkPulseDbContext> options) : base(options)
    {
    }

    public DbSet<Link> Links => Set<Link>();
    public DbSet<Click> Clicks => Set<Click>();
    public DbSet<PendingClick> PendingClicks => Set<PendingClick>();
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var dateTimeOffsetConverter = new DateTimeOffsetToStringConverter();

        if (Database.ProviderName?.Contains("Sqlite", StringComparison.Ordinal) == true)
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset?))
                        property.SetValueConverter(dateTimeOffsetConverter);
                }
            }
        }

        modelBuilder.Entity<Link>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OwnerId).IsRequired().HasMaxLength(64);
            entity.HasIndex(e => new { e.OwnerId, e.CreatedAt });
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.Slug).IsUnique();

            entity.Property(e => e.OriginalUrl).IsRequired().HasMaxLength(2048);
            entity.Property(e => e.CustomDomain).HasMaxLength(253);
            entity.Property(e => e.Folder).HasMaxLength(80);
            entity.Property(e => e.Tags).IsRequired().HasMaxLength(500);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();

            entity.HasMany(e => e.Clicks)
                  .WithOne(c => c.Link)
                  .HasForeignKey(c => c.LinkId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.OwnerId, e.Folder });
            entity.HasIndex(e => new { e.CustomDomain, e.Slug });
        });

        modelBuilder.Entity<Click>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Referrer).HasMaxLength(500);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.DeviceType).HasMaxLength(50);
            entity.Property(e => e.AccessSource).IsRequired().HasMaxLength(20).HasDefaultValue("direct");

            entity.HasIndex(e => new { e.LinkId, e.Timestamp });
            entity.HasIndex(e => new { e.LinkId, e.AccessSource });
        });

        modelBuilder.Entity<PendingClick>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Referrer).HasMaxLength(500);
            entity.Property(e => e.UserAgent).HasMaxLength(500);
            entity.Property(e => e.DeviceType).HasMaxLength(50);
            entity.Property(e => e.AccessSource).IsRequired().HasMaxLength(20).HasDefaultValue("direct");
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.LinkId);
            entity.HasOne(e => e.Link)
                .WithMany()
                .HasForeignKey(e => e.LinkId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OwnerId).IsRequired().HasMaxLength(64);
            entity.HasIndex(e => e.OwnerId).IsUnique();
            entity.Property(e => e.Username).IsRequired().HasMaxLength(50);
            entity.Property(e => e.NormalizedUsername).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.NormalizedUsername).IsUnique();
            entity.Property(e => e.PasswordHash).IsRequired().HasMaxLength(512);
            entity.Property(e => e.RecoveryCodeHash).IsRequired().HasMaxLength(512);
            entity.Property(e => e.SecurityStamp).IsRequired().HasMaxLength(64);
            entity.Property(e => e.FailedLoginAttempts).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
        });
    }
}
