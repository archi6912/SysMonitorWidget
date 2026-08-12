namespace SysMonitorWidget.Models;

/// <summary>
/// Диски через LibreHardwareMonitorLib целиком не enumerate'ятся без прав администратора
/// (проверено: без admin — 0 устройств Type=Storage, с admin — все физические диски).
/// Поэтому статус "нет прав" — на уровне СЕКЦИИ (SystemSnapshot.DisksStatus), а не отдельного диска.
/// </summary>
public sealed class DiskMetrics
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = ""; // "NVMe SSD" / "SATA SSD" / "SATA HDD" — из Hardware.Identifier
    public float LoadPercent { get; set; }
    public SensorReading Temperature { get; set; }
}
