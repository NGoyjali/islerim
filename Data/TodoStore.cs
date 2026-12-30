using System.IO;
using System.IO.Compression;
using Microsoft.EntityFrameworkCore;

namespace TodoApp.Data;

public record ProjectSummary(Project Project, int OpenCount, int DoneCount);

public record TaskData(
    string Title,
    string Description,
    string Color,
    bool IsImportant,
    DateTime? DueAt,
    bool DueHasTime,
    int? RepeatMinutes,
    Recurrence Recurrence = Recurrence.None);

public record CompletedTask(int ProjectId, DateTime CompletedAt);

public class TodoStore
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public Task InitializeAsync() => RunAsync(db =>
    {
        Directory.CreateDirectory(TodoDbContext.FolderPath);
        SafetyCopy.CreateForNewVersion(db);
        db.Database.Migrate();
        foreach (var id in db.Items.IgnoreQueryFilters().Where(i => i.DeletedAt != null).Select(i => i.Id).ToList())
            Purge(db, id);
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

    public Task DeleteProjectAsync(int id) => RunAsync(db =>
    {
        var itemIds = db.Items.IgnoreQueryFilters().Where(i => i.ProjectId == id).Select(i => i.Id).ToList();
        db.Projects.Where(p => p.Id == id).ExecuteDelete();
        itemIds.ForEach(FileStore.DeleteAll);
        return true;
    });

    public Task<List<TodoItem>> GetItemsAsync(int projectId) => RunAsync(db => FullItems(db)
        .Where(i => i.ProjectId == projectId)
        .ToList());

    public Task<List<TodoItem>> GetAllItemsAsync() => RunAsync(db => FullItems(db).ToList());

    public Task<TodoItem?> FindItemAsync(int id) => RunAsync(db => FullItems(db).SingleOrDefault(i => i.Id == id));

    public Task<List<TodoItem>> GetWeekAsync(DateTime start)
    {
        var end = start.AddDays(7);
        return RunAsync(db => db.Items.AsNoTracking()
            .Where(i => i.CompletedAt == null && i.DueAt >= start && i.DueAt < end)
            .OrderBy(i => i.DueAt).ThenBy(i => i.SortOrder).ThenBy(i => i.Id).ToList());
    }

    public Task MoveToDayAsync(int id, DateTime day) => RunAsync(db =>
    {
        var item = db.Items.SingleOrDefault(i => i.Id == id && i.CompletedAt == null);
        if (item?.DueAt is not { } due || day.Date == due.Date)
            return false;
        item.SetReminder(day.Date + due.TimeOfDay, item.DueHasTime, item.RepeatMinutes);
        item.SetRecurrence(item.Recurrence);
        db.SaveChanges();
        return true;
    });

    public Task<List<TodoItem>> GetTodayItemsAsync()
    {
        var tomorrow = DateTime.Today.AddDays(1);
        return RunAsync(db => FullItems(db).Where(i => i.CompletedAt == null && i.DueAt < tomorrow).ToList());
    }

    public Task<int> CountTodayAsync()
    {
        var tomorrow = DateTime.Today.AddDays(1);
        return RunAsync(db => db.Items.Count(i => i.CompletedAt == null && i.DueAt < tomorrow));
    }

    public Task<List<CompletedTask>> GetCompletedAsync(DateTime from, DateTime to) => RunAsync(db => db.Items
        .Where(i => i.CompletedAt >= from && i.CompletedAt < to)
        .Select(i => new CompletedTask(i.ProjectId, i.CompletedAt!.Value))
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

    public Task<TodoItem?> CompleteAsync(int id, DateTime completedAt) => RunAsync(db =>
    {
        var item = db.Items.Include(i => i.Steps).Single(i => i.Id == id);
        item.CompletedAt = completedAt;
        var next = item.TakeNextOccurrence();
        if (next != null)
            db.Items.Add(next);
        db.SaveChanges();
        return next;
    });

    public Task ReopenAsync(int id) => RunAsync(db =>
    {
        var item = db.Items.Single(i => i.Id == id);
        item.CompletedAt = null;
        if (item.RemindAt == null || item.RemindAt <= DateTime.Now)
            item.ScheduleNextReminder();
        return db.SaveChanges();
    });

    public Task DeleteItemAsync(int id) => RunAsync(db => db.Items
        .Where(i => i.Id == id)
        .ExecuteUpdate(s => s.SetProperty(i => i.DeletedAt, DateTime.Now)));

    public Task RestoreItemAsync(int id) => RunAsync(db => db.Items
        .IgnoreQueryFilters()
        .Where(i => i.Id == id)
        .ExecuteUpdate(s => s.SetProperty(i => i.DeletedAt, (DateTime?)null)));

    public Task PurgeItemAsync(int id) => RunAsync(db =>
    {
        Purge(db, id);
        return true;
    });

    public Task SnoozeAsync(int id, TimeSpan delay) => SnoozeUntilAsync(id, DateTime.Now + delay);

    public Task SnoozeUntilAsync(int id, DateTime remindAt)
    {
        return RunAsync(db => db.Items
            .Where(i => i.Id == id && i.CompletedAt == null)
            .ExecuteUpdate(s => s.SetProperty(i => i.RemindAt, remindAt)));
    }

    public Task<TaskStep> AddStepAsync(int itemId, string title) => RunAsync(db =>
    {
        var last = db.Steps.Where(s => s.ItemId == itemId).Max(s => (int?)s.SortOrder) ?? 0;
        var step = new TaskStep { ItemId = itemId, Title = title, SortOrder = last + 1 };
        db.Steps.Add(step);
        db.SaveChanges();
        return step;
    });

    public Task SetStepDoneAsync(int id, bool isDone) => RunAsync(db => db.Steps
        .Where(s => s.Id == id)
        .ExecuteUpdate(s => s.SetProperty(x => x.IsDone, isDone)));

    public Task DeleteStepAsync(int id) => RunAsync(db => db.Steps.Where(s => s.Id == id).ExecuteDelete());

    public Task<TaskFile> AddFileAsync(int itemId, string path) =>
        RunAsync(db => SaveFile(db, FileStore.Copy(itemId, path)));

    public Task<TaskFile> AddFileAsync(int itemId, string name, byte[] content) =>
        RunAsync(db => SaveFile(db, FileStore.Write(itemId, name, content)));

    public Task DeleteFileAsync(TaskFile file) => RunAsync(db =>
    {
        db.Files.Where(f => f.Id == file.Id).ExecuteDelete();
        FileStore.Delete(file);
        return true;
    });

    public Task<bool> HasFilesAsync() => RunAsync(db => db.Files.Any());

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
        var archive = Backup.IsArchive(path);
        var query = db.Projects.AsNoTracking();
        if (archive)
            query = query.Include(p => p.Items).ThenInclude(i => i.Files);
        var sources = query.AsSplitQuery()
            .Include(p => p.Items)
            .ThenInclude(i => i.Steps)
            .OrderBy(p => p.Id)
            .ToList();
        var projects = sources.Select(p => new BackupProject(p.Name, p.Color, p.CreatedAt, p.Items
                .OrderBy(i => i.Id)
                .Select(i => new BackupItem(i.Title, i.Description, i.Color, i.IsImportant, i.SortOrder,
                    i.CreatedAt, i.CompletedAt, i.DueAt, i.DueHasTime, i.RepeatMinutes,
                    i.Recurrence, i.RecurrenceDay,
                    i.Steps.OrderBy(s => s.SortOrder).Select(s => new BackupStep(s.Title, s.IsDone)).ToList(),
                    i.RemindAt, archive ? i.Files.OrderBy(f => f.Id)
                        .Select(f => new BackupFile(f.Name, Guid.Parse(f.StoredFolder), f.AddedAt)).ToList() : null))
                .ToList()))
            .ToList();
        var backup = Backup.Create(projects);
        if (archive)
            backup.SaveArchive(path, sources.SelectMany(p => p.Items).SelectMany(i => i.Files));
        else
            backup.Save(path);
        return true;
    });

    public Task<int> ImportAsync(Backup backup) => RunAsync(db =>
    {
        var pending = new List<(TodoItem Item, BackupFile File)>();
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
                    CompletedAt = entry.CompletedAt,
                    Recurrence = entry.DueAt == null ? Recurrence.None : entry.Recurrence,
                    RecurrenceDay = entry.RecurrenceDay,
                    Steps = (entry.Steps ?? [])
                        .Select((s, index) => new TaskStep { Title = s.Title, IsDone = s.IsDone, SortOrder = index + 1 })
                        .ToList()
                };
                item.SetReminder(entry.DueAt, entry.DueHasTime,
                    entry.RepeatMinutes is >= 1 and <= TodoItem.MaxRepeatMinutes ? entry.RepeatMinutes : null);
                if (entry.RemindAt is { } remindAt)
                    item.RemindAt = remindAt;
                project.Items.Add(item);
                foreach (var file in entry.Files ?? [])
                    pending.Add((item, file));
                added++;
            }
        }
        if (pending.Count == 0)
            db.SaveChanges();
        else
            RestoreFiles(db, backup.ArchivePath!, pending);
        return added;
    });

    private static void RestoreFiles(TodoDbContext db, string path, List<(TodoItem Item, BackupFile File)> pending)
    {
        using var zip = ZipFile.OpenRead(path);
        using var transaction = db.Database.BeginTransaction();
        var written = new List<TaskFile>();
        try
        {
            db.SaveChanges(); // Assign local task IDs before creating the attachment folders.
            foreach (var (item, file) in pending)
            {
                var entry = zip.GetEntry($"files/{file.Key:N}");
                if (entry is not { Length: <= FileStore.MaxSize })
                    throw new InvalidDataException(file.Name);
                using var stream = entry.Open();
                var bytes = new byte[entry.Length];
                stream.ReadExactly(bytes);
                if (stream.ReadByte() != -1)
                    throw new InvalidDataException(file.Name);
                var restored = FileStore.Write(item.Id, file.Name, bytes);
                written.Add(restored);
                restored.AddedAt = file.AddedAt;
                db.Files.Add(restored);
            }
            db.SaveChanges();
            transaction.Commit();
        }
        catch
        {
            foreach (var file in written)
                FileStore.Delete(file);
            throw;
        }
    }

    private static IQueryable<TodoItem> FullItems(TodoDbContext db) => db.Items
        .AsNoTracking()
        .Include(i => i.Steps.OrderBy(s => s.SortOrder))
        .Include(i => i.Files.OrderBy(f => f.Id))
        .AsSplitQuery();

    private static void Purge(TodoDbContext db, int id)
    {
        var deleted = db.Items.IgnoreQueryFilters().Where(i => i.Id == id && i.DeletedAt != null).ExecuteDelete();
        if (deleted > 0)
            FileStore.DeleteAll(id);
    }

    private static TaskFile SaveFile(TodoDbContext db, TaskFile file)
    {
        try
        {
            db.Files.Add(file);
            db.SaveChanges();
            return file;
        }
        catch
        {
            FileStore.Delete(file);
            throw;
        }
    }

    private static void Apply(TodoItem item, TaskData data)
    {
        item.Title = data.Title;
        item.Description = data.Description;
        item.Color = data.Color;
        item.IsImportant = data.IsImportant;
        item.SetReminder(data.DueAt, data.DueHasTime, data.RepeatMinutes);
        item.SetRecurrence(data.Recurrence);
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
