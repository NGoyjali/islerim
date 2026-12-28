using System.IO;
using Microsoft.EntityFrameworkCore;

namespace TodoApp.Data;

public record ProjectSummary(Project Project, int OpenCount, int DoneCount);

public record TaskData(string Title, string Description, string Color, bool IsImportant, DateTime? DueAt, bool DueHasTime, int? RepeatMinutes);

public class TodoStore
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public Task InitializeAsync() => RunAsync(db =>
    {
        Directory.CreateDirectory(TodoDbContext.FolderPath);
        SafetyCopy.CreateForNewVersion(db);
        db.Database.Migrate();
        return true;
    });

    public Task<List<ProjectSummary>> GetProjectsAsync() => RunAsync(db => db.Projects
        .AsNoTracking()
        .OrderBy(p => p.Id)
        .Select(p => new ProjectSummary(
            p,
            p.Items.Count(i => i.CompletedAt == null),
            p.Items.Count(i => i.CompletedAt != null)))
        .ToList());

    public Task<Project> AddProjectAsync(string name, string color) => RunAsync(db =>
    {
        var project = new Project { Name = name, Color = color, CreatedAt = DateTime.Now };
        db.Projects.Add(project);
        db.SaveChanges();
        return project;
    });

    public Task UpdateProjectAsync(int id, string name, string color) => RunAsync(db => db.Projects
        .Where(p => p.Id == id)
        .ExecuteUpdate(s => s
            .SetProperty(p => p.Name, name)
            .SetProperty(p => p.Color, color)));

    public Task DeleteProjectAsync(int id) => RunAsync(db => db.Projects
        .Where(p => p.Id == id)
        .ExecuteDelete());

    public Task<List<TodoItem>> GetItemsAsync(int projectId) => RunAsync(db => db.Items
        .AsNoTracking()
        .Where(i => i.ProjectId == projectId)
        .ToList());

    public Task<List<TodoItem>> GetAllItemsAsync() => RunAsync(db => db.Items
        .AsNoTracking()
        .ToList());

    public Task<TodoItem> AddItemAsync(int projectId, TaskData data) => RunAsync(db =>
    {
        var firstOrder = db.Items.Where(i => i.ProjectId == projectId).Min(i => (int?)i.SortOrder) ?? 0;
        var item = new TodoItem
        {
            ProjectId = projectId,
            SortOrder = firstOrder - 1,
            CreatedAt = DateTime.Now
        };
        Apply(item, data);
        db.Items.Add(item);
        db.SaveChanges();
        return item;
    });

    public Task UpdateItemAsync(int id, TaskData data) => RunAsync(db =>
    {
        Apply(db.Items.Single(i => i.Id == id), data);
        return db.SaveChanges();
    });

    public Task SetImportantAsync(int id, bool isImportant) => RunAsync(db => db.Items
        .Where(i => i.Id == id)
        .ExecuteUpdate(s => s.SetProperty(i => i.IsImportant, isImportant)));

    public Task SetCompletedAsync(int id, DateTime? completedAt) => RunAsync(db =>
    {
        var item = db.Items.Single(i => i.Id == id);
        item.CompletedAt = completedAt;
        if (completedAt == null && (item.RemindAt == null || item.RemindAt <= DateTime.Now))
            item.ScheduleNextReminder();
        return db.SaveChanges();
    });

    public Task DeleteItemAsync(int id) => RunAsync(db => db.Items
        .Where(i => i.Id == id)
        .ExecuteDelete());

    public Task SaveOrderAsync(int projectId, IReadOnlyList<int> orderedIds) => RunAsync(db =>
    {
        var items = db.Items.Where(i => i.ProjectId == projectId).ToDictionary(i => i.Id);
        for (var order = 0; order < orderedIds.Count; order++)
        {
            if (items.TryGetValue(orderedIds[order], out var item))
                item.SortOrder = order;
        }
        return db.SaveChanges();
    });

    public Task<List<TodoItem>> TakeDueRemindersAsync() => RunAsync(db =>
    {
        var now = DateTime.Now;
        var items = db.Items
            .Where(i => i.CompletedAt == null && i.RemindAt != null && i.RemindAt <= now)
            .OrderBy(i => i.RemindAt)
            .ToList();
        foreach (var item in items)
            item.ScheduleNextReminder();
        db.SaveChanges();
        return items;
    });

    public Task ExportAsync(string path) => RunAsync(db =>
    {
        var projects = db.Projects
            .AsNoTracking()
            .Include(p => p.Items)
            .OrderBy(p => p.Id)
            .ToList()
            .Select(p => new BackupProject(p.Name, p.Color, p.CreatedAt, p.Items
                .OrderBy(i => i.Id)
                .Select(i => new BackupItem(i.Title, i.Description, i.Color, i.IsImportant, i.SortOrder,
                    i.CreatedAt, i.CompletedAt, i.DueAt, i.DueHasTime, i.RepeatMinutes))
                .ToList()))
            .ToList();
        Backup.Create(projects).Save(path);
        return true;
    });

    public Task<int> ImportAsync(Backup backup) => RunAsync(db =>
    {
        var added = 0;
        var projects = db.Projects.Include(p => p.Items).OrderBy(p => p.Id).ToList();
        foreach (var source in backup.Projects)
        {
            var project = projects.FirstOrDefault(p => p.Name == source.Name);
            if (project == null)
            {
                project = new Project
                {
                    Name = source.Name,
                    Color = Palette.IsKnown(source.Color) ? source.Color : Palette.Default,
                    CreatedAt = source.CreatedAt
                };
                db.Projects.Add(project);
                projects.Add(project);
            }

            var existing = project.Items.Select(i => (i.Title, i.CreatedAt)).ToHashSet();
            foreach (var entry in source.Items)
            {
                if (!existing.Add((entry.Title, entry.CreatedAt)))
                    continue;

                var item = new TodoItem
                {
                    Title = entry.Title,
                    Description = entry.Description,
                    Color = Palette.IsKnown(entry.Color) ? entry.Color : "",
                    IsImportant = entry.IsImportant,
                    SortOrder = entry.SortOrder,
                    CreatedAt = entry.CreatedAt,
                    CompletedAt = entry.CompletedAt
                };
                item.SetReminder(entry.DueAt, entry.DueHasTime,
                    entry.RepeatMinutes is >= 1 and <= TodoItem.MaxRepeatMinutes ? entry.RepeatMinutes : null);
                project.Items.Add(item);
                added++;
            }
        }
        db.SaveChanges();
        return added;
    });

    private static void Apply(TodoItem item, TaskData data)
    {
        item.Title = data.Title;
        item.Description = data.Description;
        item.Color = data.Color;
        item.IsImportant = data.IsImportant;
        item.SetReminder(data.DueAt, data.DueHasTime, data.RepeatMinutes);
    }

    private async Task<T> RunAsync<T>(Func<TodoDbContext, T> work)
    {
        await _gate.WaitAsync();
        try
        {
            return await Task.Run(() =>
            {
                using var db = new TodoDbContext();
                return work(db);
            });
        }
        finally
        {
            _gate.Release();
        }
    }
}
