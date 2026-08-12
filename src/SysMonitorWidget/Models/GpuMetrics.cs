namespace SysMonitorWidget.Models;

/// <summary>
/// NVIDIA (RTX 5070) отдаёт полноценный "GPU Core" темп. AMD iGPU (Radeon встроенная) —
/// НЕТ сенсора температуры самого ядра, есть только "GPU VR SoC" (температура VRM/SoC).
/// TemperatureLabel хранит реальное имя сенсора, который используется, чтобы UI не выдавал
/// VR SoC за температуру ядра.
/// </summary>
public sealed class GpuMetrics
{
    public string Name { get; set; } = "";
    public string Vendor { get; set; } = ""; // "NVIDIA" / "AMD"
    public float LoadPercent { get; set; }
    public SensorReading Temperature { get; set; }
    public string TemperatureLabel { get; set; } = "Темп."; // "Core" или "VR SoC"

    // Мощность — не потребление БП, только сама видеокарта (NVIDIA "GPU Package" /
    // сумма "GPU Core"+"GPU SoC" у встроенной AMD). CPU и материнская плата недоступны
    // через LibreHardwareMonitorLib на этом железе — подтверждено вручную (см. CpuMetrics.cs).
    public SensorReading PowerWatts { get; set; }
}
