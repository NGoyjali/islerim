using System.ComponentModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using TodoApp.Data;
using TodoApp.Languages;
using TodoApp.Updates;
using TodoApp.ViewModels;

namespace TodoApp;

public partial class App : Application
{
    private readonly TodoStore _store = new();
    private EventWaitHandle? _activateSignal;
    private TrayIcon? _tray;
    private HotKey? _hotKey;
    private bool _isExiting;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Texts.Load();

        if (UpdateInstaller.TryRun(e.Args))
        {
            Shutdown();
            return;
        }

        var startHidden = e.Args.Contains(AutoStart.HiddenArgument);
        _activateSignal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName(), out var isFirst);
        if (!isFirst)
        {
            if (!startHidden)
                _activateSignal.Set();
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            ShowError(Texts.Get("error.failed"), args.Exception);
        };

        Appearance.Current.Load();
        var viewModel = new MainViewModel(_store);
        viewModel.Update = new UpdateViewModel(
            UpdateViewModel.CreateClient(), UpdateViewModel.CurrentVersion, () => viewModel.IsIdle, InstallUpdate);
        var loading = viewModel.LoadAsync();
        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        Appearance.Current.ApplyTitleBar(window);
        window.Closing += OnWindowClosing;
        SessionEnding += (_, _) =>
        {
            _isExiting = true;
            SaveTranslations();
        };
        if (!startHidden)
            window.Show();

        ThreadPool.RegisterWaitForSingleObject(
            _activateSignal,
            (_, _) => Dispatcher.BeginInvoke(window.BringToFront),
            null,
            Timeout.Infinite,
            false);

        try
        {
            await loading;
        }
        catch (Exception ex)
        {
            ShowError(Texts.Get("error.noData"), ex);
            Exit();
            return;
        }

        var quickAdd = new QuickAddWindow(viewModel);
        void OpenQuickAdd()
        {
            if (viewModel.Projects.Count > 0)
                quickAdd.Open();
            else
                window.BringToFront();
        }

        viewModel.QuickAddRequested = OpenQuickAdd;
        var reminders = new ReminderWindow(new ReminderViewModel(viewModel, window.BringToFront));
        _hotKey = new HotKey(window, OpenQuickAdd);
        _tray = new TrayIcon(projectId =>
        {
            window.BringToFront();
            if (projectId is { } id && viewModel.Dialog == null)
                viewModel.OpenProject(id);
        }, OpenQuickAdd, _hotKey.IsRegistered, Exit);
        StartReminders(viewModel, reminders);
        AutoStart.Apply();
        UpdateInstaller.CleanUp();
        await viewModel.Update.WatchAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotKey?.Dispose();
        _tray?.Dispose();
        base.OnExit(e);
    }

    private void InstallUpdate(string newExe)
    {
        UpdateInstaller.Start(newExe);
        Exit();
    }

    private new void Exit()
    {
        _isExiting = true;
        SaveTranslations();
        Shutdown();
    }

    private void SaveTranslations()
    {
        try
        {
            (MainWindow?.DataContext as MainViewModel)?.Languages.Flush();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError(Texts.Get("error.failed"), ex);
        }
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (_isExiting || _tray == null)
        {
            _isExiting = true;
            Dispatcher.BeginInvoke(Shutdown);
            return;
        }

        e.Cancel = true;
        MainWindow!.Hide();
        _tray.ShowHiddenHintOnce();
    }

    private async void StartReminders(MainViewModel viewModel, ReminderWindow window)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            try
            {
                await viewModel.RefreshDueAsync();
                var items = await _store.TakeDueRemindersAsync();
                if (items.Count == 0)
                    continue;
                if (ScreenState.IsBusy())
                    _tray?.ShowReminder(items);
                else
                    window.ShowItems(items);
            }
            catch (Exception)
            {
                continue;
            }
        }
        while (await timer.WaitForNextTickAsync());
    }

    private static string InstanceName()
    {
        const string name = @"Local\Islerim.SingleInstance";
        return TodoDbContext.IsCustomFolder
            ? name + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(TodoDbContext.FolderPath)))[..12]
            : name;
    }

    private static void ShowError(string message, Exception exception) =>
        MessageBox.Show($"{message}\n\n{Texts.Format("error.reason", exception.GetBaseException().Message)}", Texts.Get("app.name"),
            MessageBoxButton.OK, MessageBoxImage.Warning);
}
