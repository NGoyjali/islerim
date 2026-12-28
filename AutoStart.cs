using Microsoft.Win32;
using TodoApp.Data;

namespace TodoApp;

public static class AutoStart
{
    public const string HiddenArgument = "--gizli";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string DisabledValue = "AvtomatikAcilmaSonulu";

    private static string Name => TodoDbContext.IsCustomFolder ? "IslerimTest" : "Islerim";
    private static string SettingsKey => $@"Software\{Name}";

    public static bool IsEnabled
    {
        get
        {
            using var settings = Registry.CurrentUser.OpenSubKey(SettingsKey);
            return settings?.GetValue(DisabledValue) == null;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        using (var settings = Registry.CurrentUser.CreateSubKey(SettingsKey))
        {
            if (enabled)
                settings.DeleteValue(DisabledValue, false);
            else
                settings.SetValue(DisabledValue, 1);
        }
        Apply();
    }

    public static void Apply()
    {
        using var run = Registry.CurrentUser.CreateSubKey(RunKey);
        if (IsEnabled)
            run.SetValue(Name, $"\"{Environment.ProcessPath}\" {HiddenArgument}");
        else
            run.DeleteValue(Name, false);
    }
}
