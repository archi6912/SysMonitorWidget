namespace SysMonitorWidget.Models;

/// <summary>
/// Честный статус показания датчика — вместо того чтобы тихо показывать 0/заглушку,
/// UI должен явно отличать "нет данных" от "реальный ноль".
/// </summary>
public enum SensorStatus
{
    Ok,
    RequiresAdministrator,
    NotSupportedByHardware,
    SensorNotFound,
}

public readonly record struct SensorReading(float? Value, SensorStatus Status)
{
    public static SensorReading Ok(float value) => new(value, SensorStatus.Ok);
    public static SensorReading RequiresAdmin() => new(null, SensorStatus.RequiresAdministrator);
    public static SensorReading NotSupported() => new(null, SensorStatus.NotSupportedByHardware);
    public static SensorReading NotFound() => new(null, SensorStatus.SensorNotFound);
}
