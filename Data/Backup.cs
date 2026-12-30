using System.IO;
using System.IO.Compression;
using System.Text.Json.Serialization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace TodoApp.Data;

public record BackupStep(string Title, bool IsDone);

public record BackupFile(string Name, Guid Key, DateTime AddedAt);

public record BackupItem(
    string Title,
    string Description,
    string Color,
    bool IsImportant,
    int SortOrder,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    DateTime? DueAt,
    bool DueHasTime,
    int? RepeatMinutes = null,
    Recurrence Recurrence = Recurrence.None,
    int RecurrenceDay = 0,
    List<BackupStep>? Steps = null,
    DateTime? RemindAt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] List<BackupFile>? Files = null);

public record BackupProject(string Name, string Color, DateTime CreatedAt, List<BackupItem> Items);

public record Backup(string App, int Version, List<BackupProject> Projects)
{
    private const string AppName = "Islerim";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    [JsonIgnore]
    public string? ArchivePath { get; private set; }

    public static bool IsArchive(string path) => Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase);

    public void SaveArchive(string path, IEnumerable<TaskFile> files)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var zip = ZipFile.Open(temporary, ZipArchiveMode.Create))
            {
                using (var stream = zip.CreateEntry("tasks.json").Open())
                {
                    JsonSerializer.Serialize(stream, this with { Version = 2 }, Options);
                    if (stream.Position > 64 * 1024 * 1024)
                        throw new InvalidDataException("tasks.json");
                }
                foreach (var file in files)
                {
                    var source = FileStore.PathOf(file);
                    if (new FileInfo(source).Length > FileStore.MaxSize)
                        throw new InvalidDataException(file.Name);
                    zip.CreateEntryFromFile(source, $"files/{Guid.Parse(file.StoredFolder):N}");
                }
            }
            File.Move(temporary, path, true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public static Backup Create(List<BackupProject> projects) => new(AppName, 1, projects);

    public void Save(string path)
    {
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, Options));
        File.Move(temporary, path, true);
    }

    public static Backup? TryRead(string path)
    {
        try
        {
            using var zip = IsArchive(path) ? ZipFile.OpenRead(path) : null;
            if (zip != null && zip.GetEntry("tasks.json") is not { Length: <= 64 * 1024 * 1024 })
                return null;
            using var stream = zip?.GetEntry("tasks.json")!.Open();
            var backup = stream == null
                ? JsonSerializer.Deserialize<Backup>(File.ReadAllText(path), Options)
                : JsonSerializer.Deserialize<Backup>(stream, Options);
            if (backup is not { App: AppName, Projects: not null } || backup.Version != (zip == null ? 1 : 2)
                || !backup.Projects.All(IsValid))
                return null;

            var keys = new HashSet<Guid>();
            foreach (var file in backup.Projects.SelectMany(p => p.Items).SelectMany(i => i.Files ?? []))
            {
                if (file == null || !IsText(file.Name, 255) || file.Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                    || file.Name.EndsWith('.') || file.Name.EndsWith(' ') || !keys.Add(file.Key)
                    || zip?.GetEntry($"files/{file.Key:N}") is not { Length: <= FileStore.MaxSize })
                    return null;
            }
            backup.ArchivePath = zip == null ? null : path;
            return backup;
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool IsValid(BackupProject? project) =>
        project is { Items: not null }
        && IsText(project.Name, 100)
        && project.Items.All(i => i is { Description.Length: <= 4000 } && IsText(i.Title, 200)
            && Enum.IsDefined(i.Recurrence)
            && (i.Steps == null || i.Steps.All(s => s != null && IsText(s.Title, 200))));

    private static bool IsText(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength;
}
