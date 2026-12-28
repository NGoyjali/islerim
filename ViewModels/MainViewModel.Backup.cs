using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TodoApp.Data;

namespace TodoApp.ViewModels;

public partial class MainViewModel
{
    private const string BackupFilter = "İşlərim nüsxəsi (*.json)|*.json";

    [RelayCommand]
    private async Task ExportAsync()
    {
        var picker = new SaveFileDialog
        {
            Title = "Nüsxəni harada saxlayaq?",
            Filter = BackupFilter,
            DefaultExt = ".json",
            FileName = $"Islerim {DateTime.Now:yyyy-MM-dd}"
        };
        if (picker.ShowDialog() != true)
            return;

        await _store.ExportAsync(picker.FileName);
        Dialog = new DialogViewModel
        {
            Kind = DialogKind.Info,
            Heading = "Nüsxə saxlanıldı",
            Message = $"Bütün layihələr və işlər bu fayldadır:\n{picker.FileName}"
                + (await _store.HasFilesAsync() ? "\n\nİşlərə qoşulmuş fayllar və şəkillər nüsxəyə daxil deyil." : "")
        };
    }

    [RelayCommand]
    private void Import()
    {
        var picker = new OpenFileDialog { Title = "Nüsxə faylını seçin", Filter = BackupFilter };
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
                Heading = "Fayl açılmadı",
                Message = "Bu fayl İşlərim proqramının nüsxəsi deyil və ya zədələnib. Siyahınıza heç nə əlavə edilmədi."
            };
            return;
        }

        Dialog = new DialogViewModel
        {
            Kind = DialogKind.Confirm,
            Heading = "Nüsxədəki işlər əlavə edilsin?",
            Message = $"Faylda {backup.Projects.Count} layihə və {backup.Projects.Sum(p => p.Items.Count)} iş var. "
                + "İndiki işləriniz silinmir, yalnız siyahıda olmayanlar əlavə edilir.",
            ConfirmText = "Əlavə et",
            OnConfirm = async _ =>
            {
                var added = await _store.ImportAsync(backup);
                Search = "";
                await LoadProjectsAsync();
                Dialog = new DialogViewModel
                {
                    Kind = DialogKind.Info,
                    Heading = "Hazırdır",
                    Message = added == 0 ? "Fayldakı işlərin hamısı siyahınızda var idi." : $"{added} iş əlavə edildi."
                };
            }
        };
    }
}
