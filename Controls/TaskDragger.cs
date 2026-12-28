using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TodoApp.ViewModels;

namespace TodoApp.Controls;

public class TaskDragger
{
    public const string DetailsName = "Details";
    private const double ScrollZone = 36;
    private const double ScrollStep = 12;

    private readonly ItemsControl _list;
    private readonly DispatcherTimer _scrollTimer;
    private TaskViewModel? _pressed;
    private TaskViewModel? _dragged;
    private Point _pressPoint;
    private int _startIndex;
    private double _grip;

    public TaskDragger(ItemsControl list)
    {
        _list = list;
        _scrollTimer = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(25) };
        _scrollTimer.Tick += (_, _) => ScrollNearEdge(Mouse.GetPosition(_list));

        list.PreviewMouseLeftButtonDown += OnPressed;
        list.PreviewMouseMove += OnMoved;
        list.PreviewMouseLeftButtonUp += (_, _) => Release();
        list.LostMouseCapture += (_, _) => Release();
    }

    private MainViewModel ViewModel => (MainViewModel)_list.DataContext;

    private RowCollection Rows => ViewModel.Open.Rows;

    public bool IsDragging => _dragged != null;

    public void Begin(TaskViewModel item, double? pressedAt = null)
    {
        _dragged = item;
        _startIndex = Rows.IndexOf(item);
        if (TaskRows.Find(_list, _startIndex) is { } row)
            _grip = pressedAt - row.Top ?? row.Element.ActualHeight / 2;
        item.IsDragging = true;
        _scrollTimer.Start();
    }

    public void MoveTo(Point point)
    {
        if (_dragged is not { } item)
            return;

        var items = Rows;
        for (var guard = 0; guard < items.Count; guard++)
        {
            var index = items.IndexOf(item);
            if (index < 0)
                return;

            var target = Middle(index + 1) < point.Y ? index + 1
                : Middle(index - 1) > point.Y ? index - 1
                : index;
            if (target == index || !ViewModel.Open.CanSwap(item, target))
                break;

            Release(TaskRows.Find(_list, index));
            items.Move(index, target);
            _list.UpdateLayout();
        }
        Follow(item, point);
    }

    public Task DropAsync()
    {
        var item = End();
        return item == null || Rows.IndexOf(item) == _startIndex
            ? Task.CompletedTask
            : ViewModel.SaveOrderAsync();
    }

    public void Cancel()
    {
        if (End() is not { } item)
            return;

        var index = Rows.IndexOf(item);
        if (index >= 0 && _startIndex < Rows.Count)
            Rows.Move(index, _startIndex);
        _list.ReleaseMouseCapture();
    }

    private TaskViewModel? End()
    {
        var item = _dragged;
        _pressed = null;
        _dragged = null;
        _scrollTimer.Stop();
        if (item == null)
            return null;

        item.IsDragging = false;
        if (TaskRows.Find(_list, Rows.IndexOf(item)) is { } row)
            Motion.Slide(row.Element, Motion.Offset(row.Element), () => Panel.SetZIndex(row.Element, 0));
        return item;
    }

    private void OnPressed(object sender, MouseButtonEventArgs e)
    {
        _pressed = null;
        for (var element = e.OriginalSource as DependencyObject;
             element is Visual && element != _list;
             element = VisualTreeHelper.GetParent(element))
        {
            if (element is ButtonBase or ScrollBar or FrameworkElement { Name: DetailsName })
                return;
            if (element is ContentPresenter { Content: TaskViewModel item })
                _pressed = item;
        }
        _pressPoint = e.GetPosition(_list);
    }

    private void OnMoved(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _pressed == null)
            return;

        var point = e.GetPosition(_list);
        if (!IsDragging)
        {
            if (Math.Abs(point.Y - _pressPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;
            Begin(_pressed, _pressPoint.Y);
            _list.CaptureMouse();
        }
        MoveTo(point);
    }

    private async void Release()
    {
        if (!IsDragging)
        {
            _pressed = null;
            return;
        }

        var save = DropAsync();
        _list.ReleaseMouseCapture();
        await save;
    }

    private void Follow(TaskViewModel item, Point point)
    {
        if (TaskRows.Find(_list, Rows.IndexOf(item)) is not { } row)
            return;

        var top = Math.Clamp(point.Y - _grip, -8, Math.Max(0, _list.ActualHeight - row.Element.ActualHeight + 8));
        Panel.SetZIndex(row.Element, 1);
        Motion.Hold(row.Element, top - row.Top);
    }

    private static void Release(TaskRow? row)
    {
        if (row == null)
            return;
        Panel.SetZIndex(row.Element, 0);
        Motion.Hold(row.Element, 0);
    }

    private double Middle(int index) =>
        TaskRows.Find(_list, index) is { } row ? row.Top + row.Element.ActualHeight / 2
        : index < 0 ? double.NegativeInfinity
        : double.PositiveInfinity;

    private void ScrollNearEdge(Point point)
    {
        if (VisualTreeHelper.GetChildrenCount(_list) == 0 || VisualTreeHelper.GetChild(_list, 0) is not ScrollViewer viewer)
            return;

        var step = point.Y < ScrollZone ? -ScrollStep : point.Y > _list.ActualHeight - ScrollZone ? ScrollStep : 0;
        if (step == 0)
            return;

        viewer.ScrollToVerticalOffset(viewer.VerticalOffset + step);
        _list.UpdateLayout();
        MoveTo(point);
    }
}
