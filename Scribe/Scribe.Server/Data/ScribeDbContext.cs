using Microsoft.EntityFrameworkCore;
using Scribe.Server.Entities;

namespace Scribe.Server.Data;

public class ScribeDbContext : DbContext
{
    public ScribeDbContext(DbContextOptions<ScribeDbContext> options) : base(options) { }

    public DbSet<Agent> Agents => Set<Agent>();
    public DbSet<AppRelease> Releases => Set<AppRelease>();
    public DbSet<AppAction> Actions => Set<AppAction>();
    public DbSet<Operation> Operations => Set<Operation>();
    public DbSet<OperationStep> OperationSteps => Set<OperationStep>();
    public DbSet<AgentBlock> AgentBlocks => Set<AgentBlock>();
    public DbSet<AgentLog> AgentLogs => Set<AgentLog>();
    public DbSet<AppSettings> Settings => Set<AppSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Agent
        modelBuilder.Entity<Agent>(e =>
        {
            e.HasKey(a => a.Id);
            e.HasIndex(a => a.Code).IsUnique();
            e.Property(a => a.Code).IsRequired().HasMaxLength(4);
            e.HasMany(a => a.Operations).WithOne(o => o.Agent).HasForeignKey(o => o.AgentId);
            e.HasMany(a => a.Blocks).WithOne(b => b.Agent).HasForeignKey(b => b.AgentId);
            e.HasMany(a => a.Logs).WithOne(l => l.Agent).HasForeignKey(l => l.AgentId);
            // CurrentOperation is a navigation-only reference, not a proper FK to avoid circular delete
            e.HasOne(a => a.CurrentOperation).WithMany().HasForeignKey(a => a.CurrentOperationId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // AppRelease
        modelBuilder.Entity<AppRelease>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Code).IsRequired().HasMaxLength(50);
            e.HasMany(r => r.Actions).WithOne(a => a.Release).HasForeignKey(a => a.ReleaseId);
        });

        // AppAction
        modelBuilder.Entity<AppAction>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Name).IsRequired().HasMaxLength(200);
            e.Property(a => a.ActionKey).HasMaxLength(100);
            e.HasIndex(a => new { a.ActionKey, a.ReleaseId });
        });

        // Operation
        modelBuilder.Entity<Operation>(e =>
        {
            e.HasKey(o => o.Id);
            e.HasMany(o => o.Steps).WithOne(s => s.Operation).HasForeignKey(s => s.OperationId);
        });

        // OperationStep
        modelBuilder.Entity<OperationStep>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasOne(s => s.AppAction).WithMany(a => a.OperationSteps)
             .HasForeignKey(s => s.AppActionId).OnDelete(DeleteBehavior.Restrict);
        });

        // AgentBlock
        modelBuilder.Entity<AgentBlock>(e =>
        {
            e.HasKey(b => b.Id);
            e.HasIndex(b => b.BlockCode).IsUnique();
            e.Property(b => b.BlockCode).IsRequired().HasMaxLength(10);
            e.HasOne(b => b.OperationStep).WithMany().HasForeignKey(b => b.OperationStepId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // AgentLog
        modelBuilder.Entity<AgentLog>(e =>
        {
            e.HasKey(l => l.Id);
            e.HasOne(l => l.Operation).WithMany().HasForeignKey(l => l.OperationId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // AppSettings (single row)
        modelBuilder.Entity<AppSettings>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.SmtpPassword).HasMaxLength(500);
            e.Property(s => s.OpenAiApiKey).HasMaxLength(500);
        });

        // Seed default settings
        modelBuilder.Entity<AppSettings>().HasData(new AppSettings { Id = 1 });
    }
}
