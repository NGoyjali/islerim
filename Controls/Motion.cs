using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace TodoApp.Controls;

public static class Motion
{
    private static readonly IEasingFunction Ease = CreateEase();

    public static readonly DependencyProperty ProgressProperty = DependencyProperty.RegisterAttached(
        "Progress", typeof(double), typeof(Motion), new PropertyMetadata(0d, OnProgressChanged));

    public static bool IsEnabled { get; set; } = SystemParameters.ClientAreaAnimation;

    public static double GetProgress(DependencyObject element) => (double)element.GetValue(ProgressProperty);

    public static void SetProgress(DependencyObject element, double value) => element.SetValue(ProgressProperty, value);

    public static void FadeIn(UIElement element, int milliseconds = 160)
    {
        if (IsEnabled)
            element.BeginAnimation(UIElement.OpacityProperty, Create(0, 1, milliseconds));
    }

    public static void Slide(UIElement element, double from, Action? completed = null)
    {
        var shift = Shift(element);
        shift.Y = 0;
        if (!IsEnabled)
        {
            shift.BeginAnimation(TranslateTransform.YProperty, null);
            completed?.Invoke();
            return;
        }

        var animation = Create(from, 0, 200);
        if (completed != null)
            animation.Completed += (_, _) => completed();
        shift.BeginAnimation(TranslateTransform.YProperty, animation);
    }

    public static void Hold(UIElement element, double offset)
    {
        var shift = Shift(element);
        shift.BeginAnimation(TranslateTransform.YProperty, null);
        shift.Y = offset;
    }

    public static double Offset(UIElement element) => (element.RenderTransform as TranslateTransform)?.Y ?? 0;

    public static void Leave(UIElement element, Action completed)
    {
        var shift = Shift(element);
        shift.BeginAnimation(TranslateTransform.XProperty, Create(0, 48, 200));
        var fade = Create(1, 0, 200);
        fade.FillBehavior = FillBehavior.HoldEnd;
        fade.Completed += (_, _) => completed();
        element.BeginAnimation(UIElement.OpacityProperty, fade);
    }

    public static void Grow(UIElement element)
    {
        if (!IsEnabled)
            return;

        var scale = new ScaleTransform(1, 1);
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        element.RenderTransform = scale;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, Create(0.95, 1, 180));
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, Create(0.95, 1, 180));
    }

    private static void OnProgressChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        var bar = (ProgressBar)element;
        var from = bar.Value;
        bar.Value = (double)e.NewValue;
        if (IsEnabled && bar.IsVisible)
            bar.BeginAnimation(RangeBase.ValueProperty, Create(from, bar.Value, 300));
    }

    private static TranslateTransform Shift(UIElement element)
    {
        if (element.RenderTransform is TranslateTransform { IsFrozen: false } existing)
            return existing;

        var shift = new TranslateTransform();
        element.RenderTransform = shift;
        return shift;
    }

    private static DoubleAnimation Create(double from, double to, int milliseconds) =>
        new(from, to, TimeSpan.FromMilliseconds(milliseconds), FillBehavior.Stop) { EasingFunction = Ease };

    private static IEasingFunction CreateEase()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        ease.Freeze();
        return ease;
    }
}
