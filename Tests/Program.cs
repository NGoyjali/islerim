using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using TodoApp.Data;

var folder = Directory.CreateTempSubdirectory("IslerimTests-");
Environment.SetEnvironmentVariable("ISLERIM_DATA", folder.FullName);
try
{
    if (TodoDbContext.FolderPath != folder.FullName)
        throw new Exception("Expected an isolated database");

    var store = new TodoStore();
    await store.InitializeAsync();
    var project = await store.AddProjectAsync("Test", Palette.Default);
    var due = DateTime.Today.AddDays(-1);
    var item = await store.AddItemAsync(project.Id, new TaskData("Test", "", "", false, due, true, null));
    await store.SnoozeAsync(item.Id, TimeSpan.FromMinutes(10));
    var expected = (await store.FindItemAsync(item.Id))!.RemindAt;

    var path = Path.Combine(folder.FullName, "backup.json");
    await store.ExportAsync(path);
    await store.DeleteProjectAsync(project.Id);
    var backup = Backup.TryRead(path) ?? throw new Exception("Cannot read backup");
    await store.ImportAsync(backup);
    var restored = (await store.GetAllItemsAsync()).Single();
    if (expected == null || restored.RemindAt != expected || restored.DueAt != due)
        throw new Exception($"Expected reminder at {expected:O}, got {restored.RemindAt:O}");

    if (await store.ImportAsync(backup) != 0)
        throw new Exception("Duplicate import");

    // A reminder that became due in transit must be delivered exactly once.
    var json = JsonNode.Parse(File.ReadAllText(path))!;
    var task = json["Projects"]![0]!["Items"]![0]!.AsObject();
    task["RemindAt"] = DateTime.Now.AddMinutes(-1);
    File.WriteAllText(path, json.ToJsonString());
    await store.DeleteProjectAsync(restored.ProjectId);
    await store.ImportAsync(Backup.TryRead(path)!);
    if ((await store.TakeDueRemindersAsync()).Count != 1 ||
        (await store.TakeDueRemindersAsync()).Count != 0)
        throw new Exception("Expected one pending reminder");

    // Older backups have no RemindAt and must still schedule future tasks.
    await store.DeleteProjectAsync((await store.GetAllItemsAsync()).Single().ProjectId);
    var future = DateTime.Today.AddDays(2).AddHours(12);
    task.Remove("RemindAt");
    task["DueAt"] = future;
    File.WriteAllText(path, json.ToJsonString());
    await store.ImportAsync(Backup.TryRead(path)!);
    if ((await store.GetAllItemsAsync()).Single().RemindAt != future)
        throw new Exception("Legacy reminder not scheduled");

    // An absolute snooze must survive a backup without moving the deadline.
    var current = (await store.GetAllItemsAsync()).Single();
    var tomorrow = DateTime.Today.AddDays(1).AddHours(9);
    await store.SnoozeUntilAsync(current.Id, tomorrow);
    await store.ExportAsync(path);
    await store.DeleteProjectAsync(current.ProjectId);
    await store.ImportAsync(Backup.TryRead(path)!);
    var snoozed = (await store.GetAllItemsAsync()).Single();
    if (snoozed.RemindAt != tomorrow || snoozed.DueAt != future)
        throw new Exception("Absolute snooze or deadline changed during restore");

    Console.WriteLine("Backup reminder tests passed.");
}
finally
{
    SqliteConnection.ClearAllPools();
    folder.Delete(true);
}
