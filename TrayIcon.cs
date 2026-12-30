using System.IO;
using System.Windows;
using TodoApp.Data;
using TodoApp.Languages;
using Forms = System.Windows.Forms;

namespace TodoApp;

public sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private int? _projectId;

    public TrayIcon(Action<int?> open, Action quickAdd, bool hasHotKey, Action exit)
    {
        var menu = new Forms.ContextMenuStrip();
        var openItem = menu.Items.Add("", null, (_, _) => open(null));
        var quickAddItem = menu.Items.Add("", null, (_, _) => quickAdd());
        var autoStart = new Forms.ToolStripMenuItem { Checked = AutoStart.IsEnabled };
        autoStart.Click += (_, _) =>
        {
            AutoStart.SetEnabled(!autoStart.Checked);
            autoStart.Checked = AutoStart.IsEnabled;
        };
        menu.Items.Add(autoStart);
        var exitItem = menu.Items.Add("", null, (_, _) => exit());

        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Islerim;component/app.ico")).Stream;
        _icon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize),
            ContextMenuStrip = menu,
            Visible = true
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                open(null);
        };
        _icon.BalloonTipClicked += (_, _) => open(_projectId);
        Translate();
        Texts.Changed += Translate;

        void Translate()
        {
            openItem.Text = Texts.Get("tray.open");
            quickAddItem.Text = hasHotKey ? $"{Texts.Get("quick.title")} ({HotKey.Name})" : Texts.Get("quick.title");
            autoStart.Text = Texts.Get("tray.autoStart");
            exitItem.Text = Texts.Get("tray.exit");
            _icon.Text = Shorten(Texts.Get("app.name"), 100);
        }
    }

    public void ShowReminder(IReadOnlyList<TodoItem> items)
    {
        _projectId = items[0].ProjectId;
        if (items.Count == 1)
            Show(items[0].RepeatMinutes == null ? Texts.Get("reminder.heading") : Texts.Get("reminder.notDone"), items[0].Title);
        else
            Show(Texts.Format("reminder.many", items.Count), string.Join("\n", items.Take(3).Select(i => i.Title)));
    }

    public void ShowHiddenHintOnce()
    {
        var marker = Path.Combine(TodoDbContext.FolderPath, "gizlenme-izahi.txt");
        if (File.Exists(marker))
            return;

        File.WriteAllText(marker, "");
        _projectId = null;
        Show(Texts.Get("tray.staysOpen"), Texts.Get("tray.staysOpenText"));
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    private void Show(string title, string text) =>
        _icon.ShowBalloonTip(10000, Shorten(title, 60), Shorten(text, 250), Forms.ToolTipIcon.None);

    private static string Shorten(string text, int length) => text.Length > length ? text[..length] + "…" : text;
}
