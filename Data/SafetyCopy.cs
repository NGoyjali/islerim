using System.IO;
using System.Reflection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TodoApp.Data;

public static class SafetyCopy
{
    private const int KeepCount = 5;

    public static string Folder => Path.Combine(TodoDbContext.FolderPath, "ehtiyat");

    public static void CreateForNewVersion(TodoDbContext db)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (!File.Exists(connection.DataSource))
            return;

        var version = Assembly.GetExecutingAssembly().GetName().Version!.ToString(3);
        var path = Path.Combine(Folder, $"{version}-versiyasindan-evvel.db");
        if (File.Exists(path))
            return;

        try
        {
            Copy(connection, path);
            DeleteOld();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException)
        {
            if (db.Database.GetPendingMigrations().Any())
                throw;
        }
    }

    private static void Copy(SqliteConnection source, string path)
    {
        Directory.CreateDirectory(Folder);
        var temporary = path + ".tmp";
        File.Delete(temporary);
        source.Open();
        try
        {
            using var target = new SqliteConnection($"Data Source={temporary};Pooling=False");
            target.Open();
            source.BackupDatabase(target);
        }
        finally
        {
            source.Close();
        }
        File.Move(temporary, path);
    }

    private static void DeleteOld()
    {
        var old = new DirectoryInfo(Folder)
            .GetFiles("*-versiyasindan-evvel.db")
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Skip(KeepCount);
        foreach (var file in old)
            file.Delete();
    }
}
