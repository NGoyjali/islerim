using CommunityToolkit.Mvvm.Input;
using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public partial class MainViewModel
{
    [RelayCommand]
    private void AddProject() => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Project,
        Heading = Texts.Get("nav.newProject"),
        ConfirmText = Texts.Get("project.create"),
        Draft = new TaskDraft { Color = Palette.Colors[Projects.Count % Palette.Colors.Count].Hex },
        OnConfirm = async draft =>
        {
            var project = new ProjectViewModel(await _store.AddProjectAsync(draft.Title.Trim(), draft.Color));
            Projects.Add(project);
            SelectedProject = project;
        }
    };

    [RelayCommand]
    private void EditProject(ProjectViewModel project) => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Project,
        Heading = Texts.Get("project.edit"),
        ConfirmText = Texts.Get("dialog.save"),
        Draft = new TaskDraft { Title = project.Name, Color = project.Color },
        OnConfirm = async draft =>
        {
            var name = draft.Title.Trim();
            await _store.UpdateProjectAsync(project.Id, name, draft.Color);
            project.Name = name;
            project.Color = draft.Color;
        }
    };

    [RelayCommand]
    private void DeleteProject(ProjectViewModel project) => Dialog = new DialogViewModel
    {
        Kind = DialogKind.Danger,
        Heading = Texts.Get("project.deleteTitle"),
        Message = Texts.Format("project.deleteMessage", project.Name, project.OpenCount + project.DoneCount),
        ConfirmText = Texts.Get("project.delete"),
        OnConfirm = async _ =>
        {
            await _store.DeleteProjectAsync(project.Id);
            var index = Projects.IndexOf(project);
            Projects.Remove(project);
            SelectedProject = Projects.ElementAtOrDefault(Math.Min(index, Projects.Count - 1));
        }
    };

    [RelayCommand]
    private async Task ConfirmDialogAsync()
    {
        if (Dialog is not { } dialog || dialog.HasInput && !dialog.Draft.CanSave)
            return;

        await dialog.OnConfirm(dialog.Draft);
        if (Dialog == dialog)
            Dialog = null;
    }

    [RelayCommand]
    private void CancelDialog() => Dialog = null;
}
