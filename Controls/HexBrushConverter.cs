using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace TodoApp.Controls;

public class HexBrushConverter : IValueConverter
{
    public double Opacity { get; set; } = 1;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string { Length: > 0 } hex)
            return Brushes.Transparent;

        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)) { Opacity = Opacity };
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
