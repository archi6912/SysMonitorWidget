namespace SysMonitorWidget.ViewModels;

/// <summary>Стабильный ключ строки (имя диска/сети/GPU) для in-place синхронизации коллекции.</summary>
public interface IKeyedRow
{
    string Key { get; }
}
