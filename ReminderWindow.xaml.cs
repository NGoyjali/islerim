using System.Media;
using System.Windows;
using TodoApp.Controls;
using TodoApp.Data;
using TodoApp.ViewModels;

namespace TodoApp;

public partial class ReminderWindow : Window
{
    private readonly ReminderViewModel _viewModel;

    public ReminderWindow(ReminderViewModel viewModel)
    {
        InitializeComponent();
        DataContext = _viewModel = viewModel;
        SizeChanged += (_, _) => MoveToCorner();
        viewModel.Rows.CollectionChanged += (_, _) =>
        {
            if (viewModel.Rows.Count == 0)
                Hide();
        };
        Closing += (_, e) =>
        {
            e.Cancel = true;
            viewModel.CloseAllCommand.Execute(null);
        };
    }

    public void ShowItems(IReadOnlyList<TodoItem> items)
    {
        _viewModel.Add(items);
        Show();
        MoveToCorner();
        Motion.FadeIn(Panel, 220);
        SystemSounds.Exclamation.Play();
    }

    private void MoveToCorner()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - ActualWidth - 16;
        Top = area.Bottom - ActualHeight - 16;
    }
}
