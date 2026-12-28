using System.Collections.ObjectModel;

namespace TodoApp.ViewModels;

public enum RowChange
{
    Insert,
    Leave,
    Hide,
    Move,
    Resize,
    Reset
}

public class RowCollection : ObservableCollection<object>
{
    public event Action<RowChange, object?>? Changing;

    public object? Leaving { get; set; }

    public void AnnounceResize() => Changing?.Invoke(RowChange.Resize, null);

    protected override void InsertItem(int index, object item)
    {
        Changing?.Invoke(RowChange.Insert, item);
        base.InsertItem(index, item);
    }

    protected override void RemoveItem(int index)
    {
        Changing?.Invoke(ReferenceEquals(this[index], Leaving) ? RowChange.Leave : RowChange.Hide, this[index]);
        base.RemoveItem(index);
    }

    protected override void MoveItem(int oldIndex, int newIndex)
    {
        Changing?.Invoke(RowChange.Move, this[oldIndex]);
        base.MoveItem(oldIndex, newIndex);
    }

    protected override void ClearItems()
    {
        Changing?.Invoke(RowChange.Reset, null);
        base.ClearItems();
    }
}
