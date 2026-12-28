using System.ComponentModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using TodoApp.Data;
using TodoApp.Updates;
using TodoApp.ViewModels;

namespace TodoApp;

public partial class App : Application
{
    private readonly TodoStore _store = new();
    private EventWaitHandle? _activateSignal;
    private TrayIcon? _tray;
    private bool _isExiting;

    public App() => UseAzerbaijaniDates();

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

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
            ShowError("Əməliyyat alınmadı. Yenidən cəhd edin.", args.Exception);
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
        SessionEnding += (_, _) => _isExiting = true;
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
            ShowError("Yadda saxlanmış məlumatlar açıla bilmədi. Proqram bağlanacaq.", ex);
            Exit();
            return;
        }

        _tray = new TrayIcon(projectId =>
        {
            window.BringToFront();
            if (projectId is { } id && viewModel.Dialog == null)
                viewModel.OpenProject(id);
        }, Exit);
        StartReminders(viewModel);
        AutoStart.Apply();
        UpdateInstaller.CleanUp();
        await viewModel.Update.WatchAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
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
        Shutdown();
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

    private async void StartReminders(MainViewModel viewModel)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            try
            {
                viewModel.RefreshDue();
                var items = await _store.TakeDueRemindersAsync();
                if (items.Count > 0)
                    _tray?.ShowReminder(items);
            }
            catch (Exception)
            {
                continue;
            }
        }
        while (await timer.WaitForNextTickAsync());
    }

    private static void UseAzerbaijaniDates()
    {
        var culture = (CultureInfo)CultureInfo.GetCultureInfo("az-Latn-AZ").Clone();
        culture.DateTimeFormat.ShortestDayNames = ["B", "Be", "Ça", "Ç", "Ca", "C", "Ş"];
        CultureInfo.CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
    }

    private static string InstanceName()
    {
        const string name = @"Local\Islerim.SingleInstance";
        return TodoDbContext.IsCustomFolder
            ? name + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(TodoDbContext.FolderPath)))[..12]
            : name;
    }

    private static void ShowError(string message, Exception exception) =>
        MessageBox.Show($"{message}\n\nSəbəb: {exception.GetBaseException().Message}", "İşlərim",
            MessageBoxButton.OK, MessageBoxImage.Warning);
}
