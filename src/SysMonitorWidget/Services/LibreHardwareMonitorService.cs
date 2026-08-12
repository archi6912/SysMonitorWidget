using System.Security.Principal;
using LibreHardwareMonitor.Hardware;

namespace SysMonitorWidget.Services;

public sealed class HardwareInitResult
{
    public bool Succeeded { get; init; }
    public bool IsElevated { get; init; }
    public string? ErrorMessage { get; init; }

    public static HardwareInitResult Success(bool isElevated) =>
        new() { Succeeded = true, IsElevated = isElevated };

    public static HardwareInitResult Failed(string message) =>
        new() { Succeeded = false, ErrorMessage = message };
}

/// <summary>
/// Обёртка над LibreHardwareMonitorLib. Отвечает только за инициализацию/обновление
/// дерева датчиков — агрегация в модели метрик делается в отдельном сервисе (этап 3).
/// </summary>
public sealed class LibreHardwareMonitorService : IDisposable
{
    private readonly Computer _computer = new()
    {
        IsCpuEnabled = true,
        IsGpuEnabled = true,
        IsMemoryEnabled = true,
        IsStorageEnabled = false,
        IsNetworkEnabled = true,
        IsMotherboardEnabled = false,
    };

    private readonly HardwareUpdateVisitor _visitor = new();
    private bool _opened;

    public IList<IHardware> Hardware => _computer.Hardware;

    public static bool IsRunningAsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public HardwareInitResult Initialize()
    {
        try
        {
            _computer.Open();
            _opened = true;
        }
        catch (Exception ex)
        {
            return HardwareInitResult.Failed(ex.Message);
        }

        return HardwareInitResult.Success(IsRunningAsAdministrator());
    }

    /// <summary>Обновляет значения всех сенсоров. Синхронный, потенциально небыстрый вызов —
    /// вызывающий код должен запускать его в фоновом потоке (Task.Run), не на UI-потоке.</summary>
    public void Update()
    {
        _computer.Accept(_visitor);
    }

    public void Dispose()
    {
        if (_opened)
        {
            _computer.Close();
        }
    }
}
