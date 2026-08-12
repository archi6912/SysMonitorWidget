using SysMonitorWidget.Models;

namespace SysMonitorWidget.ViewModels;

public sealed class DiskRowViewModel : MetricRowViewModelBase, IKeyedRow
{
    public string Key { get; } // стабильный ключ (имя диска) для in-place обновления без пересоздания коллекции

    public DiskRowViewModel(DiskMetrics initial)
    {
        Key = initial.Name;
        Update(initial);
    }

    public void Update(DiskMetrics metrics)
    {
        Title = $"{metrics.Name} ({metrics.Type})";
        var tempPart = metrics.Temperature.Status == SensorStatus.Ok
            ? $"  {metrics.Temperature.Value:F0}°C"
            : "";
        ValueLine = $"{metrics.LoadPercent:F0}%{tempPart}";
        CompactValueLine = $"{metrics.LoadPercent:F0}%";
        PushSparklineSample(metrics.LoadPercent);

        IsWarning = metrics.LoadPercent > MetricThresholds.UsageWarnPercent
            || (metrics.Temperature.Status == SensorStatus.Ok && metrics.Temperature.Value > MetricThresholds.TemperatureWarnCelsius);
    }
}
