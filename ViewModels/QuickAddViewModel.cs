using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TodoApp.ViewModels;

public partial class QuickAddViewModel(MainViewModel main, Action close) : ObservableObject
{
    private int? _lastProjectId;

    public ObservableCollection<ProjectViewModel> Projects => main.Projects;

    [ObservableProperty]
    public partial TaskDraft Draft { get; private set; } = new();

    [ObservableProperty]
    public partial ProjectViewModel? Project { get; set; }

    public void Prepare() =>
        Project = Projects.FirstOrDefault(p => p.Id == (_lastProjectId ?? main.SelectedProject?.Id)) ?? Projects.FirstOrDefault();

    [RelayCommand]
    private async Task AddAsync()
    {
        if (Project is not { } project || !Draft.CanSave)
            return;

        await main.AddTaskAsync(project, Draft);
        _lastProjectId = project.Id;
        Draft = new TaskDraft();
        close();
    }

    [RelayCommand]
    private void Close() => close();
}
