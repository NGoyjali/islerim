using System.Windows;
using System.Windows.Input;
using TodoApp.Controls;
using TodoApp.ViewModels;

namespace TodoApp;

public partial class QuickAddWindow : Window
{
    private readonly QuickAddViewModel _viewModel;

    public QuickAddWindow(MainViewModel main)
    {
        InitializeComponent();
        DataContext = _viewModel = new QuickAddViewModel(main, Hide);
        ProjectList.PreviewMouseLeftButtonUp += (_, _) => Dispatcher.BeginInvoke(() => ProjectPopup.IsOpen = false);
        Closing += (_, e) =>
        {
            e.Cancel = true;
            Hide();
        };
    }

    public void Open()
    {
        _viewModel.Prepare();
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + area.Height / 5;
        Show();
        Activate();
        TitleBox.Focus();
        Keyboard.Focus(TitleBox);
        Motion.FadeIn(Panel);
    }
}
