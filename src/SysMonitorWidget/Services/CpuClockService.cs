using System.Diagnostics;
using System.Management;

namespace SysMonitorWidget.Services;

/// <summary>
/// LibreHardwareMonitorLib не отдаёт частоту CPU на этом железе (Clock-сенсоры null/0
/// и с admin, и без — проверено вручную). Используем тот же подход, что и сам Task Manager:
/// базовая частота из WMI Win32_Processor.MaxClockSpeed (статична, читаем один раз) x
/// счётчик производительности "% Processor Performance" (живой, отражает буст/throttle).
/// </summary>
public sealed class CpuClockService : IDisposable
{
    private readonly PerformanceCounter _perfCounter;
    private readonly float _maxClockMHz;

    public CpuClockService()
    {
        _maxClockMHz = ReadMaxClockSpeedMHz();
        _perfCounter = new PerformanceCounter("Processor Information", "% Processor Performance", "_Total");
        _perfCounter.NextValue(); // первый вызов часто возвращает 0, "прогреваем" счётчик
    }

    private static float ReadMaxClockSpeedMHz()
    {
        using var searcher = new ManagementObjectSearcher("SELECT MaxClockSpeed FROM Win32_Processor");
        foreach (ManagementObject obj in searcher.Get())
        {
            return Convert.ToSingle(obj["MaxClockSpeed"]);
        }
        return 0f;
    }

    /// <summary>Текущая эффективная частота CPU в ГГц (усреднённая по всем ядрам).</summary>
    public float GetCurrentClockGHz()
    {
        if (_maxClockMHz <= 0) return 0f;
        var performancePercent = _perfCounter.NextValue();
        var currentMHz = _maxClockMHz * (performancePercent / 100f);
        return currentMHz / 1000f;
    }

    public void Dispose() => _perfCounter.Dispose();
}
