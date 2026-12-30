using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public partial class ProjectViewModel(Project project, int openCount = 0, int doneCount = 0) : ObservableObject
{
    public int Id { get; } = project.Id;

    [ObservableProperty]
    public partial string Name { get; set; } = project.Name;

    [ObservableProperty]
    public partial string Color { get; set; } = project.Color;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress), nameof(ProgressText))]
    public partial int OpenCount { get; set; } = openCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress), nameof(ProgressText))]
    public partial int DoneCount { get; set; } = doneCount;

    private int Total => OpenCount + DoneCount;

    public double Progress => Total == 0 ? 0 : 100d * DoneCount / Total;

    public string ProgressText =>
        Total == 0 ? Texts.Get("project.noTasks")
        : OpenCount == 0 ? Texts.Format("project.allDone", DoneCount)
        : Texts.Format("project.doneOf", DoneCount, Total);

    public void Retranslate() => OnPropertyChanged(nameof(ProgressText));
}
