using System.Windows;
using SysMonitorWidget.Services;
using SysMonitorWidget.ViewModels;

namespace SysMonitorWidget;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private readonly SystemMetricsService _metricsService = new();
    private readonly CancellationTokenSource _pollingCts = new();
    private bool _naturalSizeLocked;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;

        var initResult = _metricsService.Initialize();
        if (!initResult.Succeeded)
        {
            System.Windows.MessageBox.Show($"Не удалось инициализировать датчики: {initResult.ErrorMessage}",
                "SysMonitorWidget", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        StateChanged += MainWindow_StateChanged;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        StartPolling();
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        // Компактный/развёрнутый режим меняет требуемый размер строк — окно уже "заперто"
        // в Manual-размере после первого снимка (см. LockNaturalSizeOnce), поэтому нужно
        // временно вернуть авторазмер, дать layout пересчитаться и снова зафиксировать.
        if (e.PropertyName == nameof(MainViewModel.IsCompactMode))
        {
            ReflowNaturalSize();
        }
    }

    private void ReflowNaturalSize()
    {
        _naturalSizeLocked = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        MinWidth = 0;
        MinHeight = 0;
        UpdateLayout();
        LockNaturalSizeOnce();
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        _viewModel.IsMaximized = WindowState == WindowState.Maximized;
    }

    /// <summary>Фиксирует текущий (уже авторассчитанный SizeToContent) размер окна как
    /// Width/Height и MinWidth/MinHeight, затем отключает SizeToContent — дальше окно
    /// обычное resizable, но не ужимается меньше того, что нужно для полного списка строк.
    /// Вызывается один раз, по первому реальному снимку датчиков (не на каждое обновление —
    /// иначе окно дёргалось бы от изменения ширины текста при смене цифр).</summary>
    private void LockNaturalSizeOnce()
    {
        if (_naturalSizeLocked) return;
        _naturalSizeLocked = true;

        UpdateLayout();
        Width = ActualWidth;
        Height = ActualHeight;
        MinWidth = ActualWidth;
        MinHeight = ActualHeight;
        SizeToContent = SizeToContent.Manual;
    }

    private void StartPolling()
    {
        // IProgress<T> создаётся на UI-потоке — сам захватывает SynchronizationContext,
        // поэтому Report() из фонового потока безопасно доставляет обновления в UI без
        // ручного Dispatcher.Invoke. Сам опрос (PollOnce) синхронный и потенциально небыстрый —
        // выполняется в Task.Run, не блокирует UI-поток.
        IProgress<SysMonitorWidget.Models.SystemSnapshot> progress =
            new Progress<SysMonitorWidget.Models.SystemSnapshot>(snapshot =>
            {
                _viewModel.ApplySnapshot(snapshot);
                LockNaturalSizeOnce();
            });
        var token = _pollingCts.Token;

        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var snapshot = await Task.Run(() => _metricsService.PollOnce(), token);
                    progress.Report(snapshot);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    // не даём фоновому циклу опроса упасть насовсем из-за единичной ошибки датчика
                }

                await Task.Delay(TimeSpan.FromSeconds(1.5), token);
            }
        }, token);
    }

    protected override void OnClosed(EventArgs e)
    {
        _pollingCts.Cancel();
        _metricsService.Dispose();
        base.OnClosed(e);
    }

    private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.Application.Current.Shutdown();
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    /// <summary>Открывает то же меню, что и правый клик по окну — оно же ContextMenu, поэтому
    /// все привязки/пункты остаются едиными в одном месте (MainWindow.xaml).</summary>
    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        SettingsMenu.PlacementTarget = (System.Windows.Controls.Button)sender;
        SettingsMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        SettingsMenu.IsOpen = true;
    }
}
