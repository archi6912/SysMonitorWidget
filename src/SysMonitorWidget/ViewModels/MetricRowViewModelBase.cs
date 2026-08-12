using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SysMonitorWidget.ViewModels;

/// <summary>
/// Общий базовый класс строки метрики: заголовок, составленная строка значения
/// (формат разный у каждого типа метрики, поэтому это одна готовая строка, а не
/// набор жёстко типизированных Primary/Secondary полей) и спарклайн последних значений.
/// </summary>
public abstract partial class MetricRowViewModelBase : ObservableObject
{
    private const int SparklineCapacity = 60; // ~90 сек истории при интервале опроса 1.5с

    private readonly Queue<float> _buffer = new(SparklineCapacity);
    private readonly Queue<float> _secondaryBuffer = new(SparklineCapacity);

    [ObservableProperty]
    private string _title = "";

    [ObservableProperty]
    private string _valueLine = "";

    /// <summary>Короткая версия значения для компактного режима (например, только "21%" вместо
    /// полной строки с частотой и температурой) — полная ValueLine не помещается в узкую полосу.</summary>
    [ObservableProperty]
    private string _compactValueLine = "";

    /// <summary>Строка с двумя раздельными по цвету значениями (сеть: загрузка/отдача) вместо
    /// единой ValueLine — чтобы цвет текста совпадал с цветом соответствующей линии графика.</summary>
    public bool HasDualValueText { get; protected set; }

    [ObservableProperty]
    private string _primaryValueText = "";

    [ObservableProperty]
    private string _secondaryValueText = "";

    [ObservableProperty]
    private System.Windows.Media.Brush _sparklineColor = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4F, 0xC3, 0xF7));

    /// <summary>Значение/температура превысили порог (см. MetricThresholds) — строка подсвечивается предупреждающим цветом.</summary>
    [ObservableProperty]
    private bool _isWarning;

    /// <summary>Компактный режим — узкая полоса без подписи значения. Проставляется MainViewModel при
    /// изменении настройки и при создании новой строки (GPU/диск/сеть), чтобы все строки были синхронны.</summary>
    [ObservableProperty]
    private bool _isCompactMode;

    public SparklineSeries SparklineValues { get; } = new();

    /// <summary>Вторая линия графика (например, отдача трафика у сети) — пусто, если строка её не использует.</summary>
    public SparklineSeries SparklineValuesSecondary { get; } = new();

    /// <summary>Цвет второй линии. Задаётся только строками с двумя сериями (сеть).</summary>
    [ObservableProperty]
    private System.Windows.Media.Brush _sparklineColorSecondary = System.Windows.Media.Brushes.Transparent;

    /// <summary>Фиксированная шкала 0–100% для процентных метрик (загрузка). Сеть измеряет байты/сек —
    /// там диапазон плавающий, поэтому NetworkRowViewModel выключает это в конструкторе.</summary>
    public bool SparklineUsesFixedScale { get; protected set; } = true;

    /// <summary>При автомасштабе вести отсчёт от нуля, а не от минимума данных (см. SparklineControl).</summary>
    public bool SparklineAutoScaleFromZero { get; protected set; }

    /// <summary>Уровень порога предупреждения для пунктирной линии на графике. Null — линия не рисуется.</summary>
    public float? SparklineThreshold { get; protected set; } = MetricThresholds.UsageWarnPercent;

    protected void PushSparklineSample(float value)
    {
        if (_buffer.Count >= SparklineCapacity)
        {
            _buffer.Dequeue();
        }
        _buffer.Enqueue(value);

        SparklineValues.ReplaceAll(_buffer);
    }

    /// <summary>Пушит значение второй серии графика (например, отдача трафика у сети).</summary>
    protected void PushSparklineSecondarySample(float value)
    {
        if (_secondaryBuffer.Count >= SparklineCapacity)
        {
            _secondaryBuffer.Dequeue();
        }
        _secondaryBuffer.Enqueue(value);

        SparklineValuesSecondary.ReplaceAll(_secondaryBuffer);
    }
}
