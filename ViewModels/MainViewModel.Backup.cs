using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TodoApp.Data;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public partial class MainViewModel
{
    private static string BackupFilter =>
        $"{Texts.Get("backup.full").Replace('|', ' ')} (*.zip)|*.zip|{Texts.Get("backup.fileType").Replace('|', ' ')} (*.json)|*.json";

    [RelayCommand]
    private async Task ExportAsync()
    {
        var picker = new SaveFileDialog
        {
            Title = Texts.Get("backup.where"),
            Filter = BackupFilter,
            DefaultExt = ".zip",
            FileName = $"Islerim {DateTime.Now:yyyy-MM-dd}"
        };
        if (picker.ShowDialog() != true)
            return;

        await _store.ExportAsync(picker.FileName);
        Dialog = new DialogViewModel
        {
            Kind = DialogKind.Info,
            Heading = Texts.Get("backup.saved"),
            Message = $"{Texts.Get("backup.savedMessage")}\n{picker.FileName}"
                + (!Backup.IsArchive(picker.FileName) && await _store.HasFilesAsync() ? $"\n\n{Texts.Get("backup.withoutFiles")}" : "")
        };
    }

    [RelayCommand]
    private void Import()
    {
        var picker = new OpenFileDialog { Title = Texts.Get("backup.pick"), Filter = "*.zip, *.json|*.zip;*.json" };
        if (picker.ShowDialog() == true)
            ShowImport(picker.FileName);
    }

    public void ShowImport(string path)
    {
        if (Backup.TryRead(path) is not { } backup)
        {
            Dialog = new DialogViewModel
            {
                Kind = DialogKind.Info,
                Heading = Texts.Get("file.notOpened"),
                Message = Texts.Get("backup.badFile")
            };
            return;
        }

        Dialog = new DialogViewModel
        {
            Kind = DialogKind.Confirm,
            Heading = Texts.Get("backup.addTitle"),
            Message = Texts.Format("backup.addMessage", backup.Projects.Count, backup.Projects.Sum(p => p.Items.Count)),
            ConfirmText = Texts.Get("task.add"),
            OnConfirm = async _ =>
            {
                var added = await _store.ImportAsync(backup);
                Search = "";
                await LoadProjectsAsync();
                Dialog = new DialogViewModel
                {
                    Kind = DialogKind.Info,
                    Heading = Texts.Get("backup.done"),
                    Message = added == 0 ? Texts.Get("backup.nothingNew") : Texts.Format("backup.added", added)
                };
            }
        };
    }
}
