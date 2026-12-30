using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TodoApp.Controls;
using TodoApp.ViewModels;

namespace TodoApp;

public partial class MainWindow : Window
{
    private Point _weekStart;
    private TaskViewModel? _draggedTask;

    private void StartWeekDrag(object sender, MouseButtonEventArgs e) => _weekStart = e.GetPosition(this);

    private void MoveWeekDrag(object sender, MouseEventArgs e)
    {
        if (sender is not FrameworkElement { IsMouseCaptured: true, DataContext: TaskViewModel task } row
            || e.LeftButton != MouseButtonState.Pressed)
            return;
        var delta = e.GetPosition(this) - _weekStart;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;
        row.ReleaseMouseCapture();
        _draggedTask = task;
        try
        {
            DragDrop.DoDragDrop(row, new DataObject("Islerim.WeekTask", task.Id), DragDropEffects.Move);
        }
        finally
        {
            _draggedTask = null;
        }
    }

    private void DragOverDay(object sender, DragEventArgs e)
    {
        e.Effects = _draggedTask != null ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private async void DropOnDay(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (sender is FrameworkElement { DataContext: WeekDay day } && DataContext is MainViewModel main
            && _draggedTask is { } task)
            await main.MoveToDayAsync(task, day);
    }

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
            _ = new ListAnimator(TodayList, TodayGhosts, viewModel.Today.Rows);
        };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape || !Dragger.IsDragging)
                return;
            Dragger.Cancel();
            e.Handled = true;
        };
        LookPopup.Closed += (_, _) => Appearance.Current.Save();
        LanguageList.PreviewMouseLeftButtonUp += (_, _) => Dispatcher.BeginInvoke(() => LanguagePopup.IsOpen = false);
        EditTranslationsButton.Click += (_, _) => LanguagePopup.IsOpen = false;
        NewLanguageButton.Click += (_, _) => LanguagePopup.IsOpen = false;
        ProjectList.PreviewMouseLeftButtonUp += (_, _) => ((MainViewModel)DataContext).ClearSearchCommand.Execute(null);
        ToastPanel.IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
                Motion.FadeIn(ToastPanel);
        };
        ReportPage.IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
                Motion.FadeIn(ReportPage, 220);
        };
        LanguagesPage.IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
                Motion.FadeIn(LanguagesPage, 220);
        };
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
        for (var element = e.OriginalSource as DependencyObject;
             element is Visual && element != sender;
             element = VisualTreeHelper.GetParent(element))
        {
            if (element is FrameworkElement { Name: TaskDragger.DetailsName })
                return;
        }

        if (((FrameworkElement)sender).DataContext is TaskViewModel item)
            ((MainViewModel)DataContext).ToggleItemCommand.Execute(item);
    }

    private void MoveFocus(bool dialogOpened)
    {
        if (!dialogOpened)
        {
            if (NewTitleBox.IsVisible)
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
