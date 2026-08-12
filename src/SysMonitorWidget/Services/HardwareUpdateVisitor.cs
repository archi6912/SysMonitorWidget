using LibreHardwareMonitor.Hardware;

namespace SysMonitorWidget.Services;

/// <summary>
/// Обходит дерево Hardware/SubHardware и вызывает Update() на каждом узле —
/// без этого sensor.Value остаётся null/устаревшим.
/// </summary>
public sealed class HardwareUpdateVisitor : IVisitor
{
    public void VisitComputer(IComputer computer) => computer.Traverse(this);

    public void VisitHardware(IHardware hardware)
    {
        hardware.Update();
        foreach (IHardware sub in hardware.SubHardware)
        {
            sub.Accept(this);
        }
    }

    public void VisitSensor(ISensor sensor)
    {
    }

    public void VisitParameter(IParameter parameter)
    {
    }
}
