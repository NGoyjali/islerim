using System.IO;

namespace TodoApp.Data;

public static class FileStore
{
    public const long MaxSize = 50L * 1024 * 1024;

    private static string Folder => Path.Combine(TodoDbContext.FolderPath, "fayllar");

    public static string PathOf(TaskFile file) =>
        Path.Combine(Folder, file.ItemId.ToString(), file.StoredFolder, file.Name);

    public static TaskFile Copy(int itemId, string source)
    {
        var file = Create(itemId, Path.GetFileName(source));
        File.Copy(source, PathOf(file));
        return file;
    }

    public static TaskFile Write(int itemId, string name, byte[] content)
    {
        var file = Create(itemId, name);
        try
        {
            File.WriteAllBytes(PathOf(file), content);
            return file;
        }
        catch
        {
            Delete(file);
            throw;
        }
    }

    public static void Delete(TaskFile file) => DeleteFolder(Path.GetDirectoryName(PathOf(file))!);

    public static void DeleteAll(int itemId) => DeleteFolder(Path.Combine(Folder, itemId.ToString()));

    private static TaskFile Create(int itemId, string name)
    {
        var file = new TaskFile
        {
            ItemId = itemId,
            Name = name,
            StoredFolder = Guid.NewGuid().ToString("N"),
            AddedAt = DateTime.Now
        };
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(file))!);
        return file;
    }

    private static void DeleteFolder(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }
    }
}
