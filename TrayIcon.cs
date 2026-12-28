using System.IO;
using System.Windows;
using TodoApp.Data;
using Forms = System.Windows.Forms;

namespace TodoApp;

public sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private int? _projectId;

    public TrayIcon(Action<int?> open, Action quickAdd, bool hasHotKey, Action exit)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Aç", null, (_, _) => open(null));
        menu.Items.Add(hasHotKey ? $"Sürətli əlavə ({HotKey.Name})" : "Sürətli əlavə", null, (_, _) => quickAdd());
        var autoStart = new Forms.ToolStripMenuItem("Windows ilə birlikdə açılsın") { Checked = AutoStart.IsEnabled };
        autoStart.Click += (_, _) =>
        {
            AutoStart.SetEnabled(!autoStart.Checked);
            autoStart.Checked = AutoStart.IsEnabled;
        };
        menu.Items.Add(autoStart);
        menu.Items.Add("Proqramı tam bağla", null, (_, _) => exit());

        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Islerim;component/app.ico")).Stream;
        _icon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize),
            Text = "İşlərim",
            ContextMenuStrip = menu,
            Visible = true
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                open(null);
        };
        _icon.BalloonTipClicked += (_, _) => open(_projectId);
    }

    public void ShowReminder(IReadOnlyList<TodoItem> items)
    {
        _projectId = items[0].ProjectId;
        if (items.Count == 1)
            Show(items[0].RepeatMinutes == null ? "İşin vaxtı çatdı" : "İş hələ tamamlanmayıb", items[0].Title);
        else
            Show($"{items.Count} iş gözləyir", string.Join("\n", items.Take(3).Select(i => i.Title)));
    }

    public void ShowHiddenHintOnce()
    {
        var marker = Path.Combine(TodoDbContext.FolderPath, "gizlenme-izahi.txt");
        if (File.Exists(marker))
            return;

        File.WriteAllText(marker, "");
        _projectId = null;
        Show("İşlərim açıq qalır", "Xatırlatmalar gəlsin deyə proqram saatın yanında durur. Tam bağlamaq üçün işarəsinə sağ klikləyin.");
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    private void Show(string title, string text) =>
        _icon.ShowBalloonTip(10000, title, text.Length > 250 ? text[..250] + "…" : text, Forms.ToolTipIcon.None);
}
