using System.IO;
using System.Text.Json;

namespace SysMonitorWidget.Services;

/// <summary>
/// Загрузка/сохранение AppSettings в %LocalAppData%\SysMonitorWidget\settings.json.
/// Любая ошибка ввода-вывода или парсинга проглатывается — настройки не должны мешать
/// запуску виджета (тот же принцип устойчивости, что и в App.xaml.cs / LogCrash).
/// </summary>
public sealed class SettingsService
{
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SysMonitorWidget");

    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return new AppSettings();
            }

            var json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // сохранение настроек не должно уронить приложение
        }
    }
}
