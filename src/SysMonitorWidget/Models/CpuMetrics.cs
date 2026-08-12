namespace SysMonitorWidget.Models;

/// <summary>
/// На этом железе (Ryzen 7800X3D) LibreHardwareMonitorLib не отдаёт ни частоту, ни
/// температуру CPU (клоки — null/0, Tctl/Tdie = 0.00°C и с admin, и без — проверено).
/// Частота считается отдельно через WMI Win32_Processor + счётчик "% Processor Performance"
/// (тот же подход использует сам Task Manager). Температура — честно NotSupportedByHardware.
/// </summary>
public sealed class CpuMetrics
{
    public float TotalLoadPercent { get; set; }
    public IReadOnlyList<float> PerCoreLoadPercent { get; set; } = Array.Empty<float>();
    public float ClockGHz { get; set; }
    public SensorReading Temperature { get; set; } = SensorReading.NotSupported();
}
