using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using TodoApp.ViewModels;

namespace TodoApp.Controls;

public class ListAnimator
{
    private readonly ItemsControl _list;
    private readonly Canvas _ghostLayer;
    private readonly RowCollection _items;
    private readonly HashSet<object> _inserted = [];
    private readonly Dictionary<object, FrameworkElement> _ghosts = [];
    private Dictionary<object, double> _before = [];
    private bool _isPending;
    private bool _isReset;

    public ListAnimator(ItemsControl list, Canvas ghostLayer, RowCollection items)
    {
        _list = list;
        _ghostLayer = ghostLayer;
        _items = items;
        items.Changing += OnChanging;
        list.IsVisibleChanged += (_, e) =>
        {
            if ((bool)e.NewValue)
                Motion.FadeIn(list);
        };
    }

    private void OnChanging(RowChange change, object? item)
    {
        if (!Motion.IsEnabled || !_list.IsVisible)
            return;

        if (!_isPending)
        {
            _isPending = true;
            _before = TaskRows.Get(_list).ToDictionary(r => r.Item, r => r.Top + Motion.Offset(r.Element));
            _list.Dispatcher.BeginInvoke(Play, DispatcherPriority.Normal);
        }

        if (change == RowChange.Reset)
            _isReset = true;
        else if (change == RowChange.Insert && !_isReset)
            _inserted.Add(item!);
        else if (change == RowChange.Leave && CreateGhost(item!) is { } ghost)
            _ghosts[item!] = ghost;
    }

    private void Play()
    {
        _isPending = false;
        if (_list.IsVisible)
        {
            _list.UpdateLayout();
            if (_isReset)
                Motion.FadeIn(_list);
            else
                PlayRows();
        }

        _isReset = false;
        _inserted.Clear();
        _ghosts.Clear();
        _before = [];
    }

    private void PlayRows()
    {
        foreach (var row in TaskRows.Get(_list))
        {
            if (row.Item is TaskViewModel { IsDragging: true })
                continue;

            if (_before.TryGetValue(row.Item, out var oldTop))
            {
                if (Math.Abs(oldTop - row.Top) < 0.5)
                    Motion.Hold(row.Element, 0);
                else
                    Motion.Slide(row.Element, oldTop - row.Top);
            }
            else if (_inserted.Contains(row.Item))
            {
                Motion.Slide(row.Element, -18);
                Motion.FadeIn(row.Element, 220);
            }
        }

        foreach (var (item, ghost) in _ghosts)
        {
            if (_items.Contains(item))
                continue;

            _ghostLayer.Children.Add(ghost);
            Motion.Leave(ghost, () => _ghostLayer.Children.Remove(ghost));
        }
    }

    private ContentPresenter? CreateGhost(object item)
    {
        if (TaskRows.Get(_list).Find(r => r.Item == item) is not { } row || row.Element.ActualHeight < 1)
            return null;

        var ghost = new ContentPresenter
        {
            Content = item,
            Width = row.Element.ActualWidth
        };
        Canvas.SetTop(ghost, row.Top + Motion.Offset(row.Element));
        return ghost;
    }
}
