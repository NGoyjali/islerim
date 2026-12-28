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
            e.HasOne(x => x.Project)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
