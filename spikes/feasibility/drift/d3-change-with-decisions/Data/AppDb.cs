using Microsoft.EntityFrameworkCore;

namespace Workbook.Data;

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
            e.Property(x => x.Name).IsRequired();
            e.Property(x => x.NameKey).IsRequired();
            e.HasIndex(x => x.NameKey).IsUnique();
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        b.Entity<Process>(e =>
        {
            e.Property(x => x.Name).IsRequired();
            e.Property(x => x.NameKey).IsRequired();
            e.HasIndex(x => x.NameKey).IsUnique();
            e.Property(x => x.Version).IsConcurrencyToken();
        });

        b.Entity<ProcessActor>(e =>
        {
            e.HasKey(x => new { x.ProcessId, x.ActorId });
            // RULE-4: removing a process removes its links; RULE-2: an involved actor can't be removed.
            e.HasOne(x => x.Process).WithMany(p => p.Actors).HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Actor).WithMany(a => a.Processes).HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Requirement>(e =>
        {
            e.Property(x => x.Title).IsRequired();
            e.Property(x => x.Statement).IsRequired();
            e.Property(x => x.Priority).IsRequired();
            e.Property(x => x.Status).IsRequired();
            e.Property(x => x.Version).IsConcurrencyToken();
            // RULE-3: a process with requirements can't be removed.
            e.HasOne(x => x.Process).WithMany().HasForeignKey(x => x.ProcessId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Comment>(e =>
        {
            e.Property(x => x.Text).IsRequired();
            e.Property(x => x.Author).IsRequired();
            e.HasOne<Requirement>().WithMany().HasForeignKey(x => x.RequirementId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.RequirementId);
            e.Property(x => x.WrittenAt).HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });

        b.Entity<ChangeRecord>(e =>
        {
            e.Property(x => x.ChangedAt).HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            e.Property(x => x.ChangedBy).IsRequired();
            e.HasOne<Requirement>().WithMany().HasForeignKey(x => x.RequirementId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Details).WithOne().HasForeignKey(x => x.ChangeRecordId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.RequirementId);
        });

        b.Entity<ChangeDetail>(e => e.Property(x => x.Detail).IsRequired());
    }
}
