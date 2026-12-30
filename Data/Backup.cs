using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace TodoApp.Data;

public record BackupStep(string Title, bool IsDone);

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
    DateTime? RemindAt = null);

public record BackupProject(string Name, string Color, DateTime CreatedAt, List<BackupItem> Items);

public record Backup(string App, int Version, List<BackupProject> Projects)
{
    private const string AppName = "Islerim";

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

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
            var backup = JsonSerializer.Deserialize<Backup>(File.ReadAllText(path), Options);
            return backup is { App: AppName, Version: 1, Projects: not null } && backup.Projects.All(IsValid)
                ? backup
                : null;
        }
        catch (JsonException)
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
