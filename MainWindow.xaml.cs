using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using TodoApp.Controls;
using TodoApp.ViewModels;

namespace TodoApp;

public partial class MainWindow : Window
{
    public TaskDragger Dragger { get; }

    public MainWindow()
    {
        InitializeComponent();
        Dragger = new TaskDragger(OpenList);
        DataContextChanged += (_, e) =>
        {
            if (e.NewValue is not MainViewModel viewModel)
                return;
            _ = new ListAnimator(OpenList, OpenGhosts, viewModel.Open.Rows);
            _ = new ListAnimator(DoneList, DoneGhosts, viewModel.Done.Rows);
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || !Dragger.IsDragging)
                return;
            Dragger.Cancel();
            e.Handled = true;
        };
        LookPopup.Closed += (_, _) => Appearance.Current.Save();
        ProjectList.PreviewMouseLeftButtonUp += (_, _) => ((MainViewModel)DataContext).ClearSearchCommand.Execute(null);
        DialogLayer.IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
            {
                Motion.FadeIn(DialogLayer);
                Motion.Grow(DialogCard);
            }
            Dispatcher.BeginInvoke(() => MoveFocus((bool)e.NewValue), DispatcherPriority.Input);
        };
    }

    public void BringToFront()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    private void OnCardClick(object sender, MouseButtonEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is TaskViewModel item)
            ((MainViewModel)DataContext).ToggleItemCommand.Execute(item);
    }

    private void MoveFocus(bool dialogOpened)
    {
        if (!dialogOpened)
        {
            NewTitleBox.Focus();
            return;
        }

        if (DialogNameBox.IsVisible)
        {
            DialogNameBox.Focus();
            DialogNameBox.SelectAll();
        }
        else
        {
            Keyboard.Focus(DialogCancelButton.IsVisible ? DialogCancelButton : DialogConfirmButton);
        }
    }
}
