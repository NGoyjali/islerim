using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TodoApp.ViewModels;

namespace TodoApp.Controls;

public record TaskRow(object Item, FrameworkElement Element, double Top);

public static class TaskRows
{
    public static List<TaskRow> Get(ItemsControl list)
    {
        var rows = new List<TaskRow>();
        if (FindPanel(list) is not { } panel)
            return rows;

        var panelTop = panel.TranslatePoint(new Point(), list).Y;
        foreach (UIElement child in panel.Children)
        {
            if (child is not FrameworkElement { IsVisible: true } element)
                continue;

            var item = list.ItemContainerGenerator.ItemFromContainer(element);
            if (item is TaskViewModel or DayGroup)
                rows.Add(new TaskRow(item, element, panelTop + VisualTreeHelper.GetOffset(element).Y));
        }
        return rows;
    }

    public static TaskRow? Find(ItemsControl list, int index)
    {
        if (index < 0
            || list.ItemContainerGenerator.ContainerFromIndex(index) is not FrameworkElement { IsVisible: true } element
            || VisualTreeHelper.GetParent(element) is not Panel panel)
            return null;

        var top = panel.TranslatePoint(new Point(), list).Y + VisualTreeHelper.GetOffset(element).Y;
        return new TaskRow(list.Items[index]!, element, top);
    }

    private static Panel? FindPanel(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is VirtualizingStackPanel panel)
                return panel;
            if (FindPanel(child) is { } found)
                return found;
        }
        return null;
    }
}
