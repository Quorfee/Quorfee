using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Workbook.Data;

public class WorkbookDb(DbContextOptions<WorkbookDb> options) : DbContext(options)
{
    public DbSet<Actor> Actors => Set<Actor>();
    public DbSet<Process> Processes => Set<Process>();
    public DbSet<Requirement> Requirements => Set<Requirement>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<ChangeRecord> ChangeRecords => Set<ChangeRecord>();
    public DbSet<ChangeDetail> ChangeDetails => Set<ChangeDetail>();
    public DbSet<UserSession> Sessions => Set<UserSession>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        var utc = new ValueConverter<DateTime, DateTime>(
            v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        b.Entity<Actor>(e =>
        {
            e.Property(x => x.Name).IsRequired();
            e.Property(x => x.NameKey).IsRequired();
            e.HasIndex(x => x.NameKey).IsUnique();
        });

        b.Entity<Process>(e =>
        {
            e.Property(x => x.Name).IsRequired();
            e.Property(x => x.NameKey).IsRequired();
            e.HasIndex(x => x.NameKey).IsUnique();
            e.HasMany(p => p.Actors).WithMany(a => a.Processes).UsingEntity<Dictionary<string, object>>(
                "ProcessActor",
                r => r.HasOne<Actor>().WithMany().HasForeignKey("ActorId").OnDelete(DeleteBehavior.Restrict),
                l => l.HasOne<Process>().WithMany().HasForeignKey("ProcessId").OnDelete(DeleteBehavior.Cascade));
        });

        b.Entity<Requirement>(e =>
        {
            e.Property(x => x.Title).IsRequired();
            e.Property(x => x.Statement).IsRequired();
            e.Property(x => x.Priority).HasConversion<string>();
            e.Property(x => x.Status).HasConversion<string>();
            e.HasOne(x => x.Process).WithMany().HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Comments).WithOne().HasForeignKey(x => x.RequirementId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Changes).WithOne().HasForeignKey(x => x.RequirementId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Comment>(e => e.Property(x => x.WrittenAt).HasConversion(utc));
        b.Entity<ChangeRecord>(e =>
        {
            e.Property(x => x.ChangedAt).HasConversion(utc);
            e.HasMany(x => x.Details).WithOne().HasForeignKey(x => x.ChangeRecordId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<UserSession>(e => e.Property(x => x.StartedAt).HasConversion(utc));
    }
}

/// <summary>Used only by the dotnet-ef tool when creating migrations.</summary>
public class DesignTimeFactory : IDesignTimeDbContextFactory<WorkbookDb>
{
    public WorkbookDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<WorkbookDb>().UseSqlite("Data Source=design-time.db").Options);
}
