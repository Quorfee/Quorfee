using Microsoft.EntityFrameworkCore;

namespace QfSpike.Data;

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<Actor> Actors => Set<Actor>();
    public DbSet<Process> Processes => Set<Process>();
    public DbSet<ProcessActor> ProcessActors => Set<ProcessActor>();
    public DbSet<Requirement> Requirements => Set<Requirement>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<ChangeRecord> ChangeRecords => Set<ChangeRecord>();
    public DbSet<ChangeDetail> ChangeDetails => Set<ChangeDetail>();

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
        });
        b.Entity<ProcessActor>(e =>
        {
            e.HasKey(x => new { x.ProcessId, x.ActorId });
            // RULE-4: removing a process removes its actor links.
            e.HasOne(x => x.Process).WithMany(p => p.Actors).HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Cascade);
            // RULE-2: an actor in use can't be removed (database backs up the check).
            e.HasOne(x => x.Actor).WithMany(a => a.Processes).HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<Requirement>(e =>
        {
            e.Property(x => x.Id).HasAnnotation("Sqlite:Autoincrement", true);
            e.Ignore(x => x.Reference);
            // The title limit is now 100 (checked in RequirementService), but titles of up to 120 saved by the
            // previous version are kept as they are, so the stored column still allows 120.
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.Statement).HasMaxLength(4000).IsRequired();
            e.Property(x => x.Rationale).HasMaxLength(1000);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.Property(x => x.Version).IsConcurrencyToken();
            // RULE-3: a process with requirements can't be removed.
            e.HasOne(x => x.Process).WithMany().HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Comments).WithOne().HasForeignKey(c => c.RequirementId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Changes).WithOne().HasForeignKey(c => c.RequirementId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<Comment>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Author).HasMaxLength(80).IsRequired();
        });
        b.Entity<ChangeRecord>(e =>
        {
            e.Property(x => x.ChangedBy).HasMaxLength(80).IsRequired();
            e.HasMany(x => x.Details).WithOne().HasForeignKey(d => d.ChangeRecordId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<ChangeDetail>(e => e.Property(x => x.Detail).HasMaxLength(20).IsRequired());
    }
}
