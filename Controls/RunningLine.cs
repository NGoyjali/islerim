using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace TodoApp.Controls;

public class RunningLine : FrameworkElement
{
    private const double Thickness = 2.5;
    private const double Radius = 9;
    private const double PixelsPerSecond = 220;

    private static readonly (double Length, double Opacity)[] Segments = [(170, 0.4), (100, 1)];

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(RunningLine),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly List<DashStyle> _dashes = [];
    private Window? _window;

    public RunningLine()
    {
        IsHitTestVisible = false;
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible)
                Stop();
            InvalidateVisual();
        };
        Loaded += (_, _) =>
        {
            _window = Window.GetWindow(this);
            if (_window != null)
                _window.StateChanged += OnWindowStateChanged;
        };
        Unloaded += (_, _) =>
        {
            if (_window != null)
                _window.StateChanged -= OnWindowStateChanged;
            _window = null;
            Stop();
        };
    }

    public Brush? Stroke
    {
        get => (Brush?)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public bool IsRunning => _dashes.Count > 0;

    protected override void OnRender(DrawingContext context)
    {
        Stop();
        var width = ActualWidth - Thickness;
        var height = ActualHeight - Thickness;
        if (Stroke == null || width <= 2 * Radius || height <= 2 * Radius)
            return;

        var bounds = new Rect(Thickness / 2, Thickness / 2, width, height);
        context.PushOpacity(0.35);
        context.DrawRoundedRectangle(null, new Pen(Stroke, 1), bounds, Radius, Radius);
        context.Pop();
        if (!Motion.IsEnabled || !IsVisible || _window?.WindowState == WindowState.Minimized)
            return;

        var perimeter = 2 * (width + height) - 8 * Radius + 2 * Math.PI * Radius;
        foreach (var (length, opacity) in Segments)
        {
            var dash = new DashStyle([length / Thickness, (perimeter - length) / Thickness], 0);
            dash.BeginAnimation(DashStyle.OffsetProperty, CreateAnimation(length, perimeter));
            _dashes.Add(dash);

            context.PushOpacity(opacity);
            context.DrawRoundedRectangle(null, new Pen(Stroke, Thickness) { DashStyle = dash, DashCap = PenLineCap.Flat }, bounds, Radius, Radius);
            context.Pop();
        }
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        InvalidateVisual();
    }

    private static DoubleAnimation CreateAnimation(double length, double perimeter)
    {
        var animation = new DoubleAnimation(
            length / Thickness,
            (length - perimeter) / Thickness,
            TimeSpan.FromSeconds(perimeter / PixelsPerSecond))
        {
            RepeatBehavior = RepeatBehavior.Forever
        };
        Timeline.SetDesiredFrameRate(animation, 24);
        return animation;
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (_window?.WindowState == WindowState.Minimized)
            Stop();
        else
            InvalidateVisual();
    }

    private void Stop()
    {
        foreach (var dash in _dashes)
            dash.BeginAnimation(DashStyle.OffsetProperty, null);
        _dashes.Clear();
    }
}
