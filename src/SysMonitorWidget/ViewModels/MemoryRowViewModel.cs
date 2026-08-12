using System.Windows.Media;
using SysMonitorWidget.Models;
using SysMonitorWidget.Services;

namespace SysMonitorWidget.ViewModels;

public sealed class MemoryRowViewModel : MetricRowViewModelBase
{
    public MemoryRowViewModel()
    {
        Title = Loc.T("title.memory");
        SparklineColor = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x66, 0xBB, 0x6A)); // зелёный
        Loc.Changed += () => Title = Loc.T("title.memory");
    }

    public void Update(MemoryMetrics metrics)
    {
        ValueLine = $"{metrics.UsedGB:F1}/{metrics.TotalGB:F1} {Loc.T("unit.gb")} ({metrics.UsedPercent:F0}%)";
        CompactValueLine = $"{metrics.UsedPercent:F0}%";
        PushSparklineSample(metrics.UsedPercent);

        IsWarning = metrics.UsedPercent > MetricThresholds.UsageWarnPercent;
    }
}
