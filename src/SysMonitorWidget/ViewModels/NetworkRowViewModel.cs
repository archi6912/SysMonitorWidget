using System.Windows.Media;
using SysMonitorWidget.Models;
using SysMonitorWidget.Services;

namespace SysMonitorWidget.ViewModels;

public sealed class NetworkRowViewModel : MetricRowViewModelBase, IKeyedRow
{
    // Экспоненциальное сглаживание графика — мгновенные байты/сек очень шумные (пила от пакета
    // к пакету), из-за чего линия выглядела рваной на фоне плавных процентных графиков ЦП/GPU.
    // ValueLine/PrimaryValueText показывают точное мгновенное значение, сглаживается только то,
    // что рисуется на спарклайне.
    private const float SmoothingFactor = 0.35f;
    private float? _smoothedDownload;
    private float? _smoothedUpload;

    public string Key { get; }

    public NetworkRowViewModel(NetworkMetrics initial)
    {
        Key = initial.AdapterName;
        SparklineColor = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x29, 0xB6, 0xF6)); // синий — загрузка
        SparklineColorSecondary = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xFF, 0xA7, 0x26)); // оранжевый — отдача
        SparklineUsesFixedScale = false; // байты/сек — диапазон плавающий, фиксированная шкала 0-100% не подходит
        SparklineAutoScaleFromZero = true; // тишина должна выглядеть тишиной, а не растянутым шумом
        SparklineThreshold = null;
        HasDualValueText = true; // ↓/↑ красятся в цвет своей линии графика, а не единый ValueLine
        Update(initial);
    }

    public void Update(NetworkMetrics metrics)
    {
        Title = metrics.IsWireless ? "Wi-Fi" : metrics.AdapterName;

        var downText = FormatSpeed(metrics.DownloadBytesPerSec);
        var upText = FormatSpeed(metrics.UploadBytesPerSec);
        ValueLine = $"↓ {downText}  ↑ {upText}";
        PrimaryValueText = $"↓ {downText}";
        SecondaryValueText = $"↑ {upText}";
        CompactValueLine = $"↓{downText}";

        _smoothedDownload = _smoothedDownload is null
            ? metrics.DownloadBytesPerSec
            : _smoothedDownload.Value + (metrics.DownloadBytesPerSec - _smoothedDownload.Value) * SmoothingFactor;
        _smoothedUpload = _smoothedUpload is null
            ? metrics.UploadBytesPerSec
            : _smoothedUpload.Value + (metrics.UploadBytesPerSec - _smoothedUpload.Value) * SmoothingFactor;

        PushSparklineSample(_smoothedDownload.Value);
        PushSparklineSecondarySample(_smoothedUpload.Value);
    }

    private static string FormatSpeed(float bytesPerSec)
    {
        if (bytesPerSec >= 1024 * 1024)
            return $"{bytesPerSec / (1024 * 1024):F1} {Loc.T("unit.mbPerSec")}";
        if (bytesPerSec >= 1024)
            return $"{bytesPerSec / 1024:F0} {Loc.T("unit.kbPerSec")}";
        return $"{bytesPerSec:F0} {Loc.T("unit.bytesPerSec")}";
    }
}
