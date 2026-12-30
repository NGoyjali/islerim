using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public partial class QuickAddViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private readonly Action _close;
    private int? _lastProjectId;

    public QuickAddViewModel(MainViewModel main, Action close)
    {
        _main = main;
        _close = close;
        Texts.Changed += () => Draft.Retranslate();
    }

    public ObservableCollection<ProjectViewModel> Projects => _main.Projects;

    [ObservableProperty]
    public partial TaskDraft Draft { get; private set; } = new();

    [ObservableProperty]
    public partial ProjectViewModel? Project { get; set; }

    public void Prepare() =>
        Project = Projects.FirstOrDefault(p => p.Id == (_lastProjectId ?? _main.SelectedProject?.Id)) ?? Projects.FirstOrDefault();

    [RelayCommand]
    private async Task AddAsync()
    {
        if (Project is not { } project || !Draft.CanSave)
            return;

        await _main.AddTaskAsync(project, Draft);
        _lastProjectId = project.Id;
        Draft = new TaskDraft();
        _close();
    }

    [RelayCommand]
    private void Close() => _close();
}
