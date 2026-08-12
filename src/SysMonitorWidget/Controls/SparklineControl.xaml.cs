using System.Collections;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SysMonitorWidget.Controls;

/// <summary>
/// Лёгкий мини-график последних значений — Polyline на Canvas, без сторонних chart-библиотек
/// (OxyPlot/LiveCharts избыточны для 12-20px спарклайна и противоречат требованию "лёгкое приложение").
/// </summary>
public partial class SparklineControl : System.Windows.Controls.UserControl
{
    // Верхняя граница автомасштаба тянется вверх мгновенно (всплеск сразу виден целиком),
    // а опускается постепенно — иначе после каждого всплеска шкала резко схлопывалась
    // и вся линия прыгала по вертикали от кадра к кадру.
    private const double AutoMaxDecayPerFrame = 0.06;
    private double _displayMax;

    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(IEnumerable), typeof(SparklineControl),
        new PropertyMetadata(null, OnValuesChanged));

    public IEnumerable? Values
    {
        get => (IEnumerable?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public static readonly DependencyProperty LineColorProperty = DependencyProperty.Register(
        nameof(LineColor), typeof(System.Windows.Media.Brush), typeof(SparklineControl),
        new PropertyMetadata(System.Windows.Media.Brushes.LightBlue));

    public System.Windows.Media.Brush LineColor
    {
        get => (System.Windows.Media.Brush)GetValue(LineColorProperty);
        set => SetValue(LineColorProperty, value);
    }

    /// <summary>Необязательная вторая серия (например, отдача трафика у сети, наравне с загрузкой).</summary>
    public static readonly DependencyProperty ValuesSecondaryProperty = DependencyProperty.Register(
        nameof(ValuesSecondary), typeof(IEnumerable), typeof(SparklineControl),
        new PropertyMetadata(null, OnValuesSecondaryChanged));

    public IEnumerable? ValuesSecondary
    {
        get => (IEnumerable?)GetValue(ValuesSecondaryProperty);
        set => SetValue(ValuesSecondaryProperty, value);
    }

    public static readonly DependencyProperty LineColorSecondaryProperty = DependencyProperty.Register(
        nameof(LineColorSecondary), typeof(System.Windows.Media.Brush), typeof(SparklineControl),
        new PropertyMetadata(System.Windows.Media.Brushes.Transparent));

    public System.Windows.Media.Brush LineColorSecondary
    {
        get => (System.Windows.Media.Brush)GetValue(LineColorSecondaryProperty);
        set => SetValue(LineColorSecondaryProperty, value);
    }

    /// <summary>Автомасштаб от нуля, а не от минимума данных: базовая линия остаётся на месте,
    /// а не «плавает» вместе с минимальным значением. Для трафика это единственный читаемый вариант —
    /// иначе тихий период растягивается на всю высоту и выглядит как бурная активность.</summary>
    public static readonly DependencyProperty AutoScaleFromZeroProperty = DependencyProperty.Register(
        nameof(AutoScaleFromZero), typeof(bool), typeof(SparklineControl),
        new PropertyMetadata(false, OnRedrawPropertyChanged));

    public bool AutoScaleFromZero
    {
        get => (bool)GetValue(AutoScaleFromZeroProperty);
        set => SetValue(AutoScaleFromZeroProperty, value);
    }

    /// <summary>Использовать фиксированный диапазон FixedMin..FixedMax вместо автомасштаба по видимым точкам.</summary>
    public static readonly DependencyProperty UseFixedScaleProperty = DependencyProperty.Register(
        nameof(UseFixedScale), typeof(bool), typeof(SparklineControl),
        new PropertyMetadata(false, OnRedrawPropertyChanged));

    public bool UseFixedScale
    {
        get => (bool)GetValue(UseFixedScaleProperty);
        set => SetValue(UseFixedScaleProperty, value);
    }

    public static readonly DependencyProperty FixedMinProperty = DependencyProperty.Register(
        nameof(FixedMin), typeof(double), typeof(SparklineControl),
        new PropertyMetadata(0.0, OnRedrawPropertyChanged));

    public double FixedMin
    {
        get => (double)GetValue(FixedMinProperty);
        set => SetValue(FixedMinProperty, value);
    }

    public static readonly DependencyProperty FixedMaxProperty = DependencyProperty.Register(
        nameof(FixedMax), typeof(double), typeof(SparklineControl),
        new PropertyMetadata(100.0, OnRedrawPropertyChanged));

    public double FixedMax
    {
        get => (double)GetValue(FixedMaxProperty);
        set => SetValue(FixedMaxProperty, value);
    }

    /// <summary>Уровень порога, на котором рисуется пунктирная линия. Null — линия скрыта.</summary>
    public static readonly DependencyProperty ThresholdProperty = DependencyProperty.Register(
        nameof(Threshold), typeof(float?), typeof(SparklineControl),
        new PropertyMetadata(null, OnRedrawPropertyChanged));

    public float? Threshold
    {
        get => (float?)GetValue(ThresholdProperty);
        set => SetValue(ThresholdProperty, value);
    }

    public static readonly DependencyProperty ThresholdColorProperty = DependencyProperty.Register(
        nameof(ThresholdColor), typeof(System.Windows.Media.Brush), typeof(SparklineControl),
        new PropertyMetadata(System.Windows.Media.Brushes.OrangeRed));

    public System.Windows.Media.Brush ThresholdColor
    {
        get => (System.Windows.Media.Brush)GetValue(ThresholdColorProperty);
        set => SetValue(ThresholdColorProperty, value);
    }

    public SparklineControl()
    {
        InitializeComponent();
    }

    private static void OnRedrawPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((SparklineControl)d).Redraw();

    private static void OnValuesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SparklineControl)d;

        if (e.OldValue is INotifyCollectionChanged oldNotify)
        {
            oldNotify.CollectionChanged -= control.OnCollectionChanged;
        }
        if (e.NewValue is INotifyCollectionChanged newNotify)
        {
            newNotify.CollectionChanged += control.OnCollectionChanged;
        }

        control.Redraw();
    }

    private static void OnValuesSecondaryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SparklineControl)d;

        if (e.OldValue is INotifyCollectionChanged oldNotify)
        {
            oldNotify.CollectionChanged -= control.OnCollectionChanged;
        }
        if (e.NewValue is INotifyCollectionChanged newNotify)
        {
            newNotify.CollectionChanged += control.OnCollectionChanged;
        }

        control.Redraw();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Redraw();

    private void OnSizeChanged(object sender, SizeChangedEventArgs e) => Redraw();

    private void Redraw()
    {
        var values = AsList(Values);
        var valuesSecondary = AsList(ValuesSecondary);
        var hasSecondary = valuesSecondary is { Count: >= 2 };

        if (values is null || values.Count < 2 || ActualWidth <= 0 || ActualHeight <= 0)
        {
            Line.Points.Clear();
            Line2.Points.Clear();
            Fill.Points.Clear();
            Fill2.Points.Clear();
            ThresholdLine.Points.Clear();
            EndDot.Visibility = Visibility.Collapsed;
            EndDot2.Visibility = Visibility.Collapsed;
            return;
        }

        double min, max;
        if (UseFixedScale)
        {
            min = FixedMin;
            max = FixedMax;
        }
        else
        {
            // Общий диапазон по обеим сериям, чтобы линии были сопоставимы на одной шкале
            // (иначе загрузка и отдача трафика рисовались бы каждая в свой полный масштаб).
            var dataMax = hasSecondary ? Math.Max(Max(values), Max(valuesSecondary!)) : Max(values);
            min = AutoScaleFromZero
                ? 0
                : hasSecondary ? Math.Min(Min(values), Min(valuesSecondary!)) : Min(values);

            _displayMax = dataMax >= _displayMax
                ? dataMax
                : _displayMax + (dataMax - _displayMax) * AutoMaxDecayPerFrame;
            max = _displayMax;
        }
        var range = Math.Max(max - min, 0.001); // избежать деления на 0 при постоянном значении

        double ValueToY(double value) => ActualHeight - Math.Clamp((value - min) / range * ActualHeight, 0, ActualHeight);

        Line.Points = ToPoints(values, ValueToY);
        Fill.Points = ToFillPoints(Line.Points);
        PlaceEndDot(EndDot, Line.Points);

        if (hasSecondary)
        {
            Line2.Points = ToPoints(valuesSecondary!, ValueToY);
            Fill2.Points = ToFillPoints(Line2.Points);
            PlaceEndDot(EndDot2, Line2.Points);
        }
        else
        {
            Line2.Points = new PointCollection();
            Fill2.Points = new PointCollection();
            EndDot2.Visibility = Visibility.Collapsed;
        }

        // Пунктирная линия порога предупреждения (только если попадает в видимый диапазон шкалы).
        if (Threshold.HasValue && Threshold.Value >= min && Threshold.Value <= max)
        {
            double y = ValueToY(Threshold.Value);
            ThresholdLine.Points = new PointCollection
            {
                new System.Windows.Point(0, y),
                new System.Windows.Point(ActualWidth, y),
            };
        }
        else
        {
            ThresholdLine.Points.Clear();
        }
    }

    /// <summary>Читает серию без копирования, когда она уже список (обычный случай — SparklineSeries);
    /// LINQ-путь остаётся запасным для произвольного IEnumerable из XAML.</summary>
    private static IReadOnlyList<float>? AsList(IEnumerable? source) => source switch
    {
        null => null,
        IReadOnlyList<float> list => list,
        _ => source.Cast<float>().ToArray(),
    };

    private static float Min(IReadOnlyList<float> values)
    {
        var result = values[0];
        for (int i = 1; i < values.Count; i++)
        {
            if (values[i] < result) result = values[i];
        }
        return result;
    }

    private static float Max(IReadOnlyList<float> values)
    {
        var result = values[0];
        for (int i = 1; i < values.Count; i++)
        {
            if (values[i] > result) result = values[i];
        }
        return result;
    }

    private PointCollection ToPoints(IReadOnlyList<float> values, Func<double, double> valueToY)
    {
        var points = new PointCollection(values.Count);
        for (int i = 0; i < values.Count; i++)
        {
            double x = i * ActualWidth / (values.Count - 1);
            points.Add(new System.Windows.Point(x, valueToY(values[i])));
        }
        return points;
    }

    /// <summary>Замыкает ломаную по нижнему краю — заливка под линией, как в Диспетчере задач.</summary>
    private PointCollection ToFillPoints(PointCollection linePoints)
    {
        var fill = new PointCollection(linePoints);
        fill.Add(new System.Windows.Point(ActualWidth, ActualHeight));
        fill.Add(new System.Windows.Point(0, ActualHeight));
        return fill;
    }

    private static void PlaceEndDot(System.Windows.Shapes.Ellipse dot, PointCollection linePoints)
    {
        var last = linePoints[^1];
        Canvas.SetLeft(dot, last.X - dot.Width / 2);
        Canvas.SetTop(dot, last.Y - dot.Height / 2);
        dot.Visibility = Visibility.Visible;
    }
}
