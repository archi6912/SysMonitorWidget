using System.Windows.Media;
using SysMonitorWidget.Models;
using SysMonitorWidget.Services;

namespace SysMonitorWidget.ViewModels;

public sealed class CpuRowViewModel : MetricRowViewModelBase
{
    public CpuRowViewModel()
    {
        Title = Loc.T("title.cpu");
        SparklineColor = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4F, 0xC3, 0xF7)); // голубой
        Loc.Changed += () => Title = Loc.T("title.cpu");
    }

    public void Update(CpuMetrics metrics)
    {
        var tempPart = metrics.Temperature.Status == SensorStatus.Ok
            ? $"  {metrics.Temperature.Value:F0}°C"
            : "";
        ValueLine = $"{metrics.TotalLoadPercent:F0}%  {metrics.ClockGHz:F2} {Loc.T("unit.ghz")}{tempPart}";
        CompactValueLine = $"{metrics.TotalLoadPercent:F0}%";
        PushSparklineSample(metrics.TotalLoadPercent);

        IsWarning = metrics.TotalLoadPercent > MetricThresholds.UsageWarnPercent
            || (metrics.Temperature.Status == SensorStatus.Ok && metrics.Temperature.Value > MetricThresholds.TemperatureWarnCelsius);
    }
}
