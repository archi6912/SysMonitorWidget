namespace SysMonitorWidget.Models;

public sealed class NetworkMetrics
{
    public string AdapterName { get; set; } = "";
    public float DownloadBytesPerSec { get; set; }
    public float UploadBytesPerSec { get; set; }
    public bool IsWireless { get; set; }
}
