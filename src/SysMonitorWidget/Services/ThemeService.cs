namespace SysMonitorWidget.Services;

/// <summary>
/// Переключает тему приложения, подменяя первый ResourceDictionary в
/// Application.Resources.MergedDictionaries на Themes/Dark.xaml или Themes/Light.xaml.
/// Все брэнды UI ссылаются на ключи темы через DynamicResource, поэтому подмена
/// словаря применяется мгновенно без пересоздания окна.
/// </summary>
public static class ThemeService
{
    public static void Apply(string themeName)
    {
        var theme = themeName == "Light" ? "Light" : "Dark";
        var dict = new System.Windows.ResourceDictionary
        {
            Source = new Uri($"Themes/{theme}.xaml", UriKind.Relative)
        };

        var merged = System.Windows.Application.Current.Resources.MergedDictionaries;
        var existingThemeDict = merged.FirstOrDefault(d =>
            d.Source is not null && d.Source.OriginalString.Contains("Themes/"));

        if (existingThemeDict is not null)
        {
            var index = merged.IndexOf(existingThemeDict);
            merged[index] = dict;
        }
        else
        {
            merged.Insert(0, dict);
        }
    }
}
