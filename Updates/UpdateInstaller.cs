using System.Diagnostics;
using System.IO;
using System.Windows;
using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.Updates;

public static class UpdateInstaller
{
    private const string InstallArgument = "--yenile";

    public static string Folder => Path.Combine(TodoDbContext.FolderPath, "yenilenme");

    public static void Start(string newExe)
    {
        var start = new ProcessStartInfo(newExe) { UseShellExecute = false };
        start.ArgumentList.Add(InstallArgument);
        start.ArgumentList.Add(Environment.ProcessId.ToString());
        start.ArgumentList.Add(Environment.ProcessPath!);
        using var process = Process.Start(start);
    }

    public static bool TryRun(string[] args)
    {
        if (args is not [InstallArgument, var processId, var target] || !int.TryParse(processId, out var id))
            return false;

        try
        {
            WaitForExit(id);
            Replace(target);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TimeoutException)
        {
            MessageBox.Show(
                $"{Texts.Get("update.notReplaced")}\n\n{Texts.Format("error.reason", ex.Message)}",
                Texts.Get("app.name"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        if (File.Exists(target))
            using (Process.Start(new ProcessStartInfo(target) { UseShellExecute = false })) { }
        return true;
    }

    public static async void CleanUp()
    {
        for (var attempt = 0; attempt < 5 && Directory.Exists(Folder); attempt++)
        {
            await Task.Delay(3000);
            try
            {
                Directory.Delete(Folder, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }
        }
    }

    private static void WaitForExit(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            if (!process.WaitForExit(30000))
                throw new TimeoutException(Texts.Get("update.oldRunning"));
        }
        catch (ArgumentException)
        {
            return;
        }
    }

    private static void Replace(string target)
    {
        var temporary = target + ".yeni";
        try
        {
            File.Copy(Environment.ProcessPath!, temporary, true);
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    File.Move(temporary, target, true);
                    return;
                }
                catch (Exception ex) when (attempt < 20 && ex is (IOException or UnauthorizedAccessException))
                {
                    Thread.Sleep(500);
                }
            }
        }
        catch
        {
            File.Delete(temporary);
            throw;
        }
    }
}
