using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Languages;
using TodoApp.Updates;

namespace TodoApp.ViewModels;

public enum UpdateState
{
    None,
    Available,
    Downloading,
    Ready,
    Failed
}

public partial class UpdateViewModel : ObservableObject
{
    private readonly ReleaseClient? _client;
    private readonly Version _current;
    private readonly Func<bool> _canRestart;
    private readonly Action<string> _restart;
    private AppRelease? _release;
    private string? _newExe;
    private int _checkNumber;

    public UpdateViewModel(ReleaseClient? client, Version current, Func<bool> canRestart, Action<string> restart)
    {
        _client = client;
        _current = current;
        _canRestart = canRestart;
        _restart = restart;
        Texts.Changed += () =>
        {
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(Message));
            OnPropertyChanged(nameof(ButtonText));
        };
    }

    public static Version CurrentVersion { get; } = Assembly.GetExecutingAssembly().GetName().Version!;

    public static ReleaseClient? CreateClient()
    {
        var repository = Assembly.GetExecutingAssembly()
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "UpdateRepository")?.Value;
        return string.IsNullOrWhiteSpace(repository)
            ? null
            : new ReleaseClient(new Uri($"https://github.com/{repository}/releases/"));
    }

    public string VersionText => Texts.Format("update.version", _current.ToString(3));
    public string StatusText => CheckResult.Length > 0 ? CheckResult : VersionText;
    public bool CanCheck => _client != null;
    public bool IsVisible => State != UpdateState.None;
    public bool HasButton => State is UpdateState.Available or UpdateState.Ready or UpdateState.Failed;

    public string Message => State switch
    {
        UpdateState.Available => Texts.Format("update.available", _release!.Version),
        UpdateState.Downloading => Texts.Format("update.downloading", Progress),
        UpdateState.Ready => Texts.Get("update.ready"),
        UpdateState.Failed => Texts.Get("update.failed"),
        _ => ""
    };

    public string ButtonText => State switch
    {
        UpdateState.Ready => Texts.Get("update.restart"),
        UpdateState.Failed => Texts.Get("update.retry"),
        _ => Texts.Get("update.install")
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible), nameof(HasButton), nameof(Message), nameof(ButtonText))]
    public partial UpdateState State { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Message))]
    public partial int Progress { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial string CheckResult { get; private set; } = "";

    public async Task WatchAsync()
    {
        if (_client == null)
            return;

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
        do
            await TryCheckAsync();
        while (await timer.WaitForNextTickAsync());
    }

    [RelayCommand]
    private async Task CheckAsync()
    {
        CheckResult = Texts.Get("update.checking");
        CheckResult = !await TryCheckAsync() ? Texts.Get("update.checkFailed")
            : State == UpdateState.None ? Texts.Get("update.latest")
            : "";
        ClearResultLater(++_checkNumber);
    }

    private async void ClearResultLater(int checkNumber)
    {
        await Task.Delay(TimeSpan.FromSeconds(5));
        if (checkNumber == _checkNumber && !CheckCommand.IsRunning)
            CheckResult = "";
    }

    [RelayCommand]
    private async Task InstallAsync()
    {
        if (_client == null || _release == null)
            return;

        try
        {
            if (_newExe == null)
            {
                Progress = 0;
                State = UpdateState.Downloading;
                _newExe = await _client.DownloadAsync(_release, UpdateInstaller.Folder, new Progress<int>(p => Progress = p));
                State = UpdateState.Ready;
                if (!_canRestart())
                    return;
            }
            _restart(_newExe);
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            _newExe = null;
            State = UpdateState.Failed;
        }
    }

    private async Task<bool> TryCheckAsync()
    {
        if (_client == null || State is UpdateState.Downloading or UpdateState.Ready)
            return true;

        try
        {
            if (await _client.GetNewerAsync(_current) is not { } release)
                return true;

            _release = release;
            State = UpdateState.Available;
            OnPropertyChanged(nameof(Message));
            return true;
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            return false;
        }
    }

    private static bool IsExpected(Exception ex) =>
        ex is HttpRequestException or IOException or InvalidDataException or OperationCanceledException
            or JsonException or UnauthorizedAccessException or System.ComponentModel.Win32Exception;
}
