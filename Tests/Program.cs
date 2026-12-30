using System.Text.Json.Nodes;
using System.IO.Compression;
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

    var zipPath = Path.Combine(folder.FullName, "backup.zip");
    await store.AddFileAsync(snoozed.Id, "şəkil.png", new byte[] { 1, 2 });
    var second = await store.AddFileAsync(snoozed.Id, "şəkil.png", new byte[] { 3 });
    await store.ExportAsync(zipPath);
    File.Delete(FileStore.PathOf(second));
    try
    {
        await store.ExportAsync(zipPath);
        throw new Exception("Export ignored missing file");
    }
    catch (FileNotFoundException) { }
    await store.DeleteProjectAsync(snoozed.ProjectId);
    var archive = Backup.TryRead(zipPath) ?? throw new Exception("Cannot read ZIP");
    if (await store.ImportAsync(archive) != 1 || await store.ImportAsync(archive) != 0)
        throw new Exception("ZIP import count");
    var imported = (await store.GetAllItemsAsync()).Single();
    var files = imported.Files.OrderBy(f => f.Id).ToList();
    if (files.Count != 2 || files.Any(f => f.Name != "şəkil.png")
        || File.ReadAllBytes(FileStore.PathOf(files[0])) is not [1, 2]
        || File.ReadAllBytes(FileStore.PathOf(files[1])) is not [3]
        || imported.RemindAt != tomorrow)
        throw new Exception("Attachment round trip");

    await store.DeleteProjectAsync(imported.ProjectId);
    using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Update))
        zip.Entries.Last().Delete();
    if (Backup.TryRead(zipPath) != null)
        throw new Exception("Accepted incomplete ZIP");
    try
    {
        await store.ImportAsync(archive);
        throw new Exception("Archive changed after confirmation");
    }
    catch (InvalidDataException) { }
    if ((await store.GetProjectsAsync()).Count != 0 ||
        Directory.EnumerateFiles(Path.Combine(folder.FullName, "fayllar"), "*", SearchOption.AllDirectories).Any())
        throw new Exception("Incomplete rollback");

    Console.WriteLine("Backup tests passed.");
}
finally
{
    SqliteConnection.ClearAllPools();
    folder.Delete(true);
}
