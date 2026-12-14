using Microsoft.EntityFrameworkCore;

namespace QfWorkbook.Data;

public class WorkbookDb(DbContextOptions<WorkbookDb> options) : DbContext(options)
{
    public DbSet<Actor> Actors => Set<Actor>();
    public DbSet<Process> Processes => Set<Process>();
    public DbSet<Requirement> Requirements => Set<Requirement>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<ChangeRecord> ChangeRecords => Set<ChangeRecord>();
    public DbSet<Counter> Counters => Set<Counter>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Actor>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
            e.Property(x => x.NameKey).HasMaxLength(80).IsRequired();
            e.HasIndex(x => x.NameKey).IsUnique();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        b.Entity<Process>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.NameKey).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.NameKey).IsUnique();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Version).IsConcurrencyToken();
            // Removing a process removes its links to actors (RULE-4); an actor
            // that is still linked can't be removed (RULE-2).
            e.HasMany(x => x.Actors).WithMany(x => x.Processes)
                .UsingEntity<Dictionary<string, object>>(
                    "ProcessActor",
                    r => r.HasOne<Actor>().WithMany().HasForeignKey("ActorId").OnDelete(DeleteBehavior.Restrict),
                    l => l.HasOne<Process>().WithMany().HasForeignKey("ProcessId").OnDelete(DeleteBehavior.Cascade));
        });

        b.Entity<Requirement>(e =>
        {
            e.HasIndex(x => x.Number).IsUnique();
            e.Ignore(x => x.Reference);
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.Statement).HasMaxLength(4000).IsRequired();
            e.Property(x => x.Priority).HasMaxLength(10).IsRequired();
            e.Property(x => x.Status).HasMaxLength(10).IsRequired();
            e.Property(x => x.Version).IsConcurrencyToken();
            // A process with requirements can't be removed (RULE-3).
            e.HasOne(x => x.Process).WithMany().HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Comments).WithOne().HasForeignKey(x => x.RequirementId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Changes).WithOne().HasForeignKey(x => x.RequirementId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Comment>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Author).HasMaxLength(80).IsRequired();
        });

        b.Entity<ChangeRecord>(e =>
        {
            e.Property(x => x.ChangedBy).HasMaxLength(80).IsRequired();
            e.Property(x => x.Kind).HasMaxLength(10).IsRequired();
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.ChangeRecordId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ChangeItem>(e => e.Property(x => x.Detail).HasMaxLength(20).IsRequired());

        b.Entity<Counter>(e => e.HasKey(x => x.Name));
    }
}
