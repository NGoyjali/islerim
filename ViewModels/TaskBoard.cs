using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Languages;

namespace TodoApp.ViewModels;

public partial class TaskBoard : ObservableObject
{
    private readonly bool _isDone;
    private readonly string _emptyKey;
    private readonly TaskFilter _filter;
    private readonly List<TaskViewModel> _items = [];
    private readonly Dictionary<DateTime, DayGroup> _groups = [];
    private readonly Dictionary<DateTime, DayGroup> _filteredGroups = [];
    private DateTime _today = DateTime.Today;

    public TaskBoard(bool isDone, TaskFilter filter, string? emptyKey = null)
    {
        _emptyKey = emptyKey ?? (isDone ? "list.doneEmpty" : "list.openEmpty");
        _isDone = isDone;
        _filter = filter;
        filter.Changed += () =>
        {
            _filteredGroups.Clear();
            Sync();
        };
    }

    public RowCollection Rows { get; } = [];
    public IReadOnlyList<TaskViewModel> Items => _items;

    [ObservableProperty]
    public partial string EmptyText { get; private set; } = "";

    public void Load(IEnumerable<TaskViewModel> items, bool keepGroups)
    {
        Clear();
        if (!keepGroups)
            _groups.Clear();
        _items.AddRange(items);
        Sync();
    }

    public void Clear()
    {
        _items.Clear();
        Rows.Clear();
        EmptyText = "";
    }

    public void Add(TaskViewModel item)
    {
        _items.Add(item);
        Sync();
    }

    public bool Remove(TaskViewModel item)
    {
        if (!_items.Remove(item))
            return false;

        Rows.Leaving = item;
        Sync();
        Rows.Leaving = null;
        return true;
    }

    public void Reveal(TaskViewModel item)
    {
        GroupOf(item).IsExpanded = true;
        Sync();
    }

    public void RefreshDue()
    {
        foreach (var item in _items)
            item.RefreshDue();
        if (_today == DateTime.Today)
            return;

        _today = DateTime.Today;
        Sync();
    }

    public bool CanSwap(TaskViewModel item, int targetRow) =>
        targetRow >= 0
        && targetRow < Rows.Count
        && Rows[targetRow] is TaskViewModel other
        && other.IsImportant == item.IsImportant
        && DayOf(other) == DayOf(item);

    public List<int> CommitRowOrder()
    {
        var visible = new Queue<TaskViewModel>(Rows.OfType<TaskViewModel>());
        var isVisible = visible.ToHashSet();
        var ordered = _items.Select(i => isVisible.Contains(i) ? visible.Dequeue() : i).ToList();
        for (var order = 0; order < ordered.Count; order++)
            ordered[order].SortOrder = order;

        _items.Clear();
        _items.AddRange(ordered);
        return ordered.Select(i => i.Id).ToList();
    }

    public void Sync()
    {
        _items.Sort(Compare);
        var rows = new List<object>();
        foreach (var day in _items.Where(_filter.Matches).GroupBy(DayOf))
        {
            var items = day.ToList();
            var group = GroupOf(items[0]);
            group.Update(items.Count);
            rows.Add(group);
            if (group.IsExpanded)
                rows.AddRange(items);
        }

        Apply(rows);
        EmptyText =
            _items.Count == 0 ? Texts.Get(_emptyKey)
            : rows.Count == 0 ? Texts.Get("filter.none")
            : "";
    }

    public void Retranslate()
    {
        foreach (var item in _items)
            item.Retranslate();
        Sync();
    }

    private void Apply(List<object> rows)
    {
        var wanted = rows.ToHashSet();
        for (var i = Rows.Count - 1; i >= 0; i--)
        {
            if (!wanted.Contains(Rows[i]))
                Rows.RemoveAt(i);
        }

        for (var i = 0; i < rows.Count; i++)
        {
            if (i < Rows.Count && ReferenceEquals(Rows[i], rows[i]))
                continue;

            var current = Rows.IndexOf(rows[i]);
            if (current >= 0)
                Rows.Move(current, i);
            else
                Rows.Insert(i, rows[i]);
        }
    }

    private DayGroup GroupOf(TaskViewModel item)
    {
        var day = DayOf(item);
        var groups = _filter.IsActive ? _filteredGroups : _groups;
        if (!groups.TryGetValue(day, out var group))
        {
            var isExpanded = !_isDone || _filter.IsActive || day == DateTime.Today;
            groups[day] = group = new DayGroup(day, isExpanded, Sync);
        }
        return group;
    }

    private DateTime DayOf(TaskViewModel item)
    {
        if (_isDone)
            return item.CompletedAt?.Date ?? DateTime.Today;
        if (item.DueAt is not { } dueAt)
            return DayGroup.NoDate;
        return dueAt.Date < DateTime.Today ? DayGroup.Overdue : dueAt.Date;
    }

    private int Compare(TaskViewModel a, TaskViewModel b)
    {
        if (_isDone)
        {
            var completed = Nullable.Compare(b.CompletedAt, a.CompletedAt);
            return completed != 0 ? completed : b.Id.CompareTo(a.Id);
        }

        var day = DayOf(a).CompareTo(DayOf(b));
        if (day != 0)
            return day;
        if (a.IsImportant != b.IsImportant)
            return a.IsImportant ? -1 : 1;
        return a.SortOrder != b.SortOrder ? a.SortOrder.CompareTo(b.SortOrder) : b.Id.CompareTo(a.Id);
    }
}
