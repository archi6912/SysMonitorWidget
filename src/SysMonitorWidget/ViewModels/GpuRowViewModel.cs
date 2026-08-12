using System.Windows.Media;
using SysMonitorWidget.Models;
using SysMonitorWidget.Services;

namespace SysMonitorWidget.ViewModels;

public sealed class GpuRowViewModel : MetricRowViewModelBase, IKeyedRow
{
    public string Key { get; }

    public GpuRowViewModel(GpuMetrics initial)
    {
        Key = initial.Name;
        SparklineColor = new SolidColorBrush(initial.Vendor switch
        {
            "NVIDIA" => System.Windows.Media.Color.FromRgb(0x26, 0xA6, 0x9A), // бирюзовый
            "AMD" => System.Windows.Media.Color.FromRgb(0xEF, 0x53, 0x50), // красный (бренд AMD)
            _ => System.Windows.Media.Color.FromRgb(0x78, 0x90, 0x9C),
        });
        Update(initial);
    }

    public void Update(GpuMetrics metrics)
    {
        Title = metrics.Name;
        var tempText = metrics.Temperature.Status switch
        {
            SensorStatus.Ok => $"{metrics.Temperature.Value:F0}°C",
            SensorStatus.NotSupportedByHardware => Loc.T("unit.na"),
            _ => "?",
        };
        var powerText = metrics.PowerWatts.Status == SensorStatus.Ok
            ? $"  {metrics.PowerWatts.Value:F0} {Loc.T("unit.watt")}"
            : "";
        ValueLine = $"{metrics.LoadPercent:F0}%  {metrics.TemperatureLabel}: {tempText}{powerText}";
        CompactValueLine = $"{metrics.LoadPercent:F0}%";
        PushSparklineSample(metrics.LoadPercent);

        IsWarning = metrics.LoadPercent > MetricThresholds.UsageWarnPercent
            || (metrics.Temperature.Status == SensorStatus.Ok && metrics.Temperature.Value > MetricThresholds.TemperatureWarnCelsius);
    }
}
