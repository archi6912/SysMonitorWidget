namespace SysMonitorWidget.Models;

public sealed class MemoryMetrics
{
    public float UsedGB { get; set; }
    public float TotalGB { get; set; }
    public float UsedPercent { get; set; }
}
