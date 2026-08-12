namespace SysMonitorWidget.Services;

/// <summary>
/// Пользовательские настройки виджета — персистятся в %LocalAppData%\SysMonitorWidget\settings.json.
/// Простой POCO для System.Text.Json, без валидации — при повреждении файла SettingsService
/// просто возвращает значения по умолчанию (см. SettingsService.Load).
/// </summary>
public sealed class AppSettings
{
    public bool ShowCpu { get; set; } = true;
    public bool ShowMemory { get; set; } = true;
    public bool ShowGpu { get; set; } = true;
    public bool ShowDisk { get; set; } = true;
    public bool ShowNetwork { get; set; } = true;

    public bool IsCompactMode { get; set; }

    /// <summary>"Dark" или "Light" — имя ResourceDictionary в Themes/.</summary>
    public string Theme { get; set; } = "Dark";

    /// <summary>"Ru" или "En".</summary>
    public string Language { get; set; } = "Ru";
}
