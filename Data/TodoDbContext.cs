using System.IO;
using Microsoft.EntityFrameworkCore;

namespace TodoApp.Data;

public class TodoDbContext : DbContext
{
    public static string FolderPath { get; } =
        Environment.GetEnvironmentVariable("ISLERIM_DATA")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Islerim");

    public static bool IsCustomFolder { get; } = Environment.GetEnvironmentVariable("ISLERIM_DATA") != null;

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<TodoItem> Items => Set<TodoItem>();

    public DbSet<TaskStep> Steps => Set<TaskStep>();
    public DbSet<TaskFile> Files => Set<TaskFile>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite($"Data Source={Path.Combine(FolderPath, "islerim.db")}");
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Project>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Color).HasMaxLength(9);
        });

        model.Entity<TodoItem>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.Color).HasMaxLength(9);
            e.HasIndex(x => new { x.ProjectId, x.CompletedAt });
            e.HasIndex(x => x.RemindAt);
            e.HasIndex(x => x.DueAt);
            e.HasQueryFilter(x => x.DeletedAt == null);
            e.HasMany(x => x.Steps).WithOne().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Files).WithOne().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Project)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<TaskStep>().Property(x => x.Title).HasMaxLength(200);
        model.Entity<TaskFile>().Property(x => x.Name).HasMaxLength(260);
        model.Entity<TaskFile>().Property(x => x.StoredFolder).HasMaxLength(32);
    }
}
