using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SysMonitorWidget.Models;
using SysMonitorWidget.Services;

namespace SysMonitorWidget.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly SettingsService _settingsService = new();
    private readonly AppSettings _settings;

    /// <summary>Идёт первичная загрузка настроек — SaveSettings() должен молчать (см. конструктор).</summary>
    private bool _isLoadingSettings;

    public CpuRowViewModel Cpu { get; } = new();
    public MemoryRowViewModel Memory { get; } = new();
    public ObservableCollection<DiskRowViewModel> Disks { get; } = new();
    public ObservableCollection<NetworkRowViewModel> NetworkAdapters { get; } = new();
    public ObservableCollection<GpuRowViewModel> Gpus { get; } = new();

    // --- Настройки: видимые метрики, компактный режим, тема — persisted в settings.json ---

    [ObservableProperty]
    private bool _showCpu = true;

    [ObservableProperty]
    private bool _showMemory = true;

    [ObservableProperty]
    private bool _showGpu = true;

    [ObservableProperty]
    private bool _showDisk = true;

    [ObservableProperty]
    private bool _showNetwork = true;

    [ObservableProperty]
    private bool _isCompactMode;

    [ObservableProperty]
    private bool _isDarkTheme = true;

    [ObservableProperty]
    private bool _isEnglish;

    // --- Тексты пунктов меню — свойства, а не статичный XAML-текст, чтобы менялись при переключении
    // языка. Обновляются через OnPropertyChanged(string.Empty) в OnIsEnglishChanged (см. ниже). ---
    public string MenuAlwaysOnTopText => Loc.T("menu.alwaysOnTop");

    /// <summary>Как у темы и языка — пункт называется по тому, ВО ЧТО переключит клик.</summary>
    public string CompactModeToggleText => Loc.T(IsCompactMode ? "menu.switchToExpanded" : "menu.switchToCompact");

    /// <summary>Пункт меню темы называется по тому, ВО ЧТО переключит клик — как в языке ниже:
    /// "Тёмная тема" видна, когда сейчас светлая, и наоборот. Обычный чекбокс с фиксированным
    /// текстом сбивал бы с толку — по одному чекбоксу непонятно, что именно он означает.</summary>
    public string ThemeToggleText => Loc.T(IsDarkTheme ? "menu.switchToLight" : "menu.switchToDark");

    /// <summary>Пункт меню языка называется на языке, НА КОТОРЫЙ переключит клик (а не на текущем) —
    /// это была явная просьба пользователя вместо чекбокса с постоянной подписью "English".</summary>
    public string LanguageToggleText => Loc.T(IsEnglish ? "menu.switchToRussian" : "menu.switchToEnglish");

    public string MenuShowText => Loc.T("menu.show");
    public string MenuShowCpuText => Loc.T("menu.showCpu");
    public string MenuShowMemoryText => Loc.T("menu.showMemory");
    public string MenuShowGpuText => Loc.T("menu.showGpu");
    public string MenuShowDiskText => Loc.T("menu.showDisk");
    public string MenuShowNetworkText => Loc.T("menu.showNetwork");
    public string MenuExitText => Loc.T("menu.exit");
    public string SettingsTooltipText => Loc.T("menu.settingsTooltip");

    public MainViewModel()
    {
        _settings = _settingsService.Load();

        // Присваивания ниже поднимают On*Changed, а те вызывают SaveSettings(). Без этого флага
        // первое же применённое значение записывало на диск ещё не догруженное состояние остальных
        // полей: например, сохранённая светлая тема затирала язык обратно на русский, потому что
        // IsEnglish на тот момент ещё не был присвоен.
        _isLoadingSettings = true;
        try
        {
            ShowCpu = _settings.ShowCpu;
            ShowMemory = _settings.ShowMemory;
            ShowGpu = _settings.ShowGpu;
            ShowDisk = _settings.ShowDisk;
            ShowNetwork = _settings.ShowNetwork;
            IsCompactMode = _settings.IsCompactMode;
            IsDarkTheme = _settings.Theme != "Light";

            Loc.Current = _settings.Language == "En" ? AppLanguage.English : AppLanguage.Russian;
            IsEnglish = Loc.Current == AppLanguage.English;
        }
        finally
        {
            _isLoadingSettings = false;
        }

        ApplyCompactModeToRow(Cpu);
        ApplyCompactModeToRow(Memory);
        ThemeService.Apply(_settings.Theme);
    }

    partial void OnShowCpuChanged(bool value) => SaveSettings();
    partial void OnShowMemoryChanged(bool value) => SaveSettings();
    partial void OnShowGpuChanged(bool value) => SaveSettings();
    partial void OnShowDiskChanged(bool value) => SaveSettings();
    partial void OnShowNetworkChanged(bool value) => SaveSettings();

    partial void OnIsCompactModeChanged(bool value)
    {
        ApplyCompactModeToRow(Cpu);
        ApplyCompactModeToRow(Memory);
        foreach (var disk in Disks) ApplyCompactModeToRow(disk);
        foreach (var net in NetworkAdapters) ApplyCompactModeToRow(net);
        foreach (var gpu in Gpus) ApplyCompactModeToRow(gpu);
        OnPropertyChanged(nameof(CompactModeToggleText));
        SaveSettings();
    }

    partial void OnIsDarkThemeChanged(bool value)
    {
        ThemeService.Apply(value ? "Dark" : "Light");
        OnPropertyChanged(nameof(ThemeToggleText));
        SaveSettings();
    }

    partial void OnIsEnglishChanged(bool value)
    {
        Loc.Current = value ? AppLanguage.English : AppLanguage.Russian;
        OnPropertyChanged(string.Empty); // обновляет все Menu*Text-биндинги разом
        SaveSettings();
    }

    private void ApplyCompactModeToRow(MetricRowViewModelBase row) => row.IsCompactMode = IsCompactMode;

    private void SaveSettings()
    {
        if (_isLoadingSettings) return;

        _settings.ShowCpu = ShowCpu;
        _settings.ShowMemory = ShowMemory;
        _settings.ShowGpu = ShowGpu;
        _settings.ShowDisk = ShowDisk;
        _settings.ShowNetwork = ShowNetwork;
        _settings.IsCompactMode = IsCompactMode;
        _settings.Theme = IsDarkTheme ? "Dark" : "Light";
        _settings.Language = IsEnglish ? "En" : "Ru";
        _settingsService.Save(_settings);
    }

    // --- Настройки окна (Topmost/прозрачность) — сохранение в settings.json будет добавлено на этапе 6 ---
    [ObservableProperty]
    private bool _isTopmost = true;

    [ObservableProperty]
    private double _backgroundOpacity = 0.85;

    // В развёрнутом на весь экран виде прозрачность отключается независимо от настройки —
    // разворот на весь экран выглядит странно с полупрозрачным фоном поверх рабочего стола.
    [ObservableProperty]
    private bool _isMaximized;

    [ObservableProperty]
    private double _effectiveBackgroundOpacity = 0.85;

    partial void OnBackgroundOpacityChanged(double value) => RecomputeEffectiveOpacity();
    partial void OnIsMaximizedChanged(bool value) => RecomputeEffectiveOpacity();

    private void RecomputeEffectiveOpacity() => EffectiveBackgroundOpacity = IsMaximized ? 1.0 : BackgroundOpacity;

    [RelayCommand]
    private void ToggleTopmost() => IsTopmost = !IsTopmost;

    [RelayCommand]
    private void ToggleCompactMode() => IsCompactMode = !IsCompactMode;

    [RelayCommand]
    private void ToggleTheme() => IsDarkTheme = !IsDarkTheme;

    [RelayCommand]
    private void ToggleLanguage() => IsEnglish = !IsEnglish;

    /// <summary>Вызывается из фонового опроса (через IProgress, уже на UI-потоке).
    /// Обновляет существующие Row-VM in-place по ключу, не пересоздавая коллекции.</summary>
    public void ApplySnapshot(SystemSnapshot snapshot)
    {
        Cpu.Update(snapshot.Cpu);
        Memory.Update(snapshot.Memory);

        // Без прав администратора LibreHardwareMonitor вообще не перечисляет диски — показывать
        // нечего, поэтому секция просто остаётся пустой.
        if (snapshot.DisksSectionStatus == SensorStatus.RequiresAdministrator)
        {
            Disks.Clear();
        }
        else
        {
            SyncCollection(Disks, snapshot.Disks, d => d.Name, (vm, d) => vm.Update(d), d => CreateRow(new DiskRowViewModel(d)));
        }

        SyncCollection(NetworkAdapters, snapshot.NetworkAdapters, n => n.AdapterName, (vm, n) => vm.Update(n), n => CreateRow(new NetworkRowViewModel(n)));
        SyncCollection(Gpus, snapshot.Gpus, g => g.Name, (vm, g) => vm.Update(g), g => CreateRow(new GpuRowViewModel(g)));
    }

    /// <summary>Проставляет текущий компактный режим вновь созданной строке — иначе новая
    /// строка (например, только что подключённый GPU) появится в "полном" виде, пока
    /// пользователь не переключит режим ещё раз.</summary>
    private TVm CreateRow<TVm>(TVm row) where TVm : MetricRowViewModelBase
    {
        row.IsCompactMode = IsCompactMode;
        return row;
    }

    /// <summary>Обновляет существующие VM по ключу in-place; добавляет новые, убирает исчезнувшие.
    /// Не пересоздаёт всю коллекцию каждый тик — дешевле для WPF binding engine, не дёргает спарклайны.</summary>
    private static void SyncCollection<TVm, TModel>(
        ObservableCollection<TVm> collection,
        IReadOnlyList<TModel> latest,
        Func<TModel, string> keyOf,
        Action<TVm, TModel> update,
        Func<TModel, TVm> create)
        where TVm : class, IKeyedRow
    {
        var latestKeys = latest.Select(keyOf).ToHashSet();

        for (int i = collection.Count - 1; i >= 0; i--)
        {
            if (!latestKeys.Contains(collection[i].Key))
            {
                collection.RemoveAt(i);
            }
        }

        foreach (var model in latest)
        {
            var key = keyOf(model);
            var existing = collection.FirstOrDefault(vm => vm.Key == key);
            if (existing is not null)
            {
                update(existing, model);
            }
            else
            {
                collection.Add(create(model));
            }
        }
    }
}
