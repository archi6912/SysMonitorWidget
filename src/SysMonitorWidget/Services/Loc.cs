namespace SysMonitorWidget.Services;

public enum AppLanguage { Russian, English }

/// <summary>
/// Простая статическая локализация RU/EN — без ResX/сателлитных сборок, т.к. строк немного
/// (пункты меню, единицы измерения). Смена языка поднимает Changed — подписчики (заголовки строк,
/// MainViewModel) перечитывают Loc.T(...) и обновляют свои свойства.
/// </summary>
public static class Loc
{
    private static AppLanguage _current = AppLanguage.Russian;

    public static event Action? Changed;

    public static AppLanguage Current
    {
        get => _current;
        set
        {
            if (_current == value) return;
            _current = value;
            Changed?.Invoke();
        }
    }

    private static readonly Dictionary<string, (string Ru, string En)> Strings = new()
    {
        ["title.cpu"] = ("ЦП", "CPU"),
        ["title.memory"] = ("Память", "Memory"),

        ["menu.alwaysOnTop"] = ("Всегда сверху", "Always on top"),
        ["menu.switchToCompact"] = ("Компактный режим", "Compact mode"),
        ["menu.switchToExpanded"] = ("Развёрнутый режим", "Expanded mode"),
        ["menu.switchToLight"] = ("Светлая тема", "Light theme"),
        ["menu.switchToDark"] = ("Тёмная тема", "Dark theme"),
        ["menu.switchToEnglish"] = ("English", "English"),
        ["menu.switchToRussian"] = ("Русский", "Русский"),
        ["menu.show"] = ("Показывать", "Show"),
        ["menu.showCpu"] = ("ЦП", "CPU"),
        ["menu.showMemory"] = ("Память", "Memory"),
        ["menu.showGpu"] = ("GPU", "GPU"),
        ["menu.showDisk"] = ("Диски", "Disks"),
        ["menu.showNetwork"] = ("Сеть / Wi-Fi", "Network / Wi-Fi"),
        ["menu.exit"] = ("Выход", "Exit"),
        ["menu.settingsTooltip"] = ("Настройки", "Settings"),

        ["unit.ghz"] = ("ГГц", "GHz"),
        ["unit.watt"] = ("Вт", "W"),
        ["unit.gb"] = ("ГБ", "GB"),
        ["unit.na"] = ("н/д", "N/A"),
        ["unit.bytesPerSec"] = ("Б/с", "B/s"),
        ["unit.kbPerSec"] = ("КБ/с", "KB/s"),
        ["unit.mbPerSec"] = ("МБ/с", "MB/s"),
    };

    public static string T(string key) => Strings.TryGetValue(key, out var v) ? (Current == AppLanguage.Russian ? v.Ru : v.En) : key;
}
