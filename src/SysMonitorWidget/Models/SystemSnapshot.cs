namespace SysMonitorWidget.Models;

public sealed class SystemSnapshot
{
    public required CpuMetrics Cpu { get; init; }
    public required MemoryMetrics Memory { get; init; }
    public required IReadOnlyList<DiskMetrics> Disks { get; init; }
    public required SensorStatus DisksSectionStatus { get; init; } // Ok или RequiresAdministrator — см. DiskMetrics
    public required IReadOnlyList<NetworkMetrics> NetworkAdapters { get; init; }
    public required IReadOnlyList<GpuMetrics> Gpus { get; init; }
    public required bool IsElevated { get; init; }
}
