using LibreHardwareMonitor.Hardware;
using SysMonitorWidget.Models;

namespace SysMonitorWidget.Services;

/// <summary>
/// Агрегирует дерево LibreHardwareMonitorLib в SystemSnapshot. Правила, подтверждённые
/// вручную на реальном железе (Ryzen 7800X3D + RTX 5070 + AMD Radeon iGPU), см. комментарии
/// в Models/CpuMetrics.cs, Models/GpuMetrics.cs, Models/DiskMetrics.cs.
/// </summary>
public sealed class SystemMetricsService : IDisposable
{
    private readonly LibreHardwareMonitorService _hardware = new();
    private readonly CpuClockService _cpuClock = new();
    private bool _isElevated;

    public HardwareInitResult Initialize()
    {
        var result = _hardware.Initialize();
        _isElevated = result.IsElevated;
        return result;
    }

    /// <summary>Синхронный, потенциально небыстрый опрос — вызывать из Task.Run, не на UI-потоке.</summary>
    public SystemSnapshot PollOnce()
    {
        _hardware.Update();

        CpuMetrics cpu = BuildCpuMetrics();
        MemoryMetrics memory = BuildMemoryMetrics();
        var disks = BuildDiskMetrics(out var disksStatus);
        var network = BuildNetworkMetrics();
        var gpus = BuildGpuMetrics();

        return new SystemSnapshot
        {
            Cpu = cpu,
            Memory = memory,
            Disks = disks,
            DisksSectionStatus = disksStatus,
            NetworkAdapters = network,
            Gpus = gpus,
            IsElevated = _isElevated,
        };
    }

    private CpuMetrics BuildCpuMetrics()
    {
        var cpuHw = _hardware.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Cpu);
        var metrics = new CpuMetrics { ClockGHz = _cpuClock.GetCurrentClockGHz() };

        if (cpuHw is null)
        {
            metrics.Temperature = SensorReading.NotFound();
            return metrics;
        }

        var totalLoad = cpuHw.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Load && s.Name == "CPU Total");
        metrics.TotalLoadPercent = totalLoad?.Value ?? 0f;

        metrics.PerCoreLoadPercent = cpuHw.Sensors
            .Where(s => s.SensorType == SensorType.Load && s.Name.StartsWith("CPU Core #"))
            .Select(s => s.Value ?? 0f)
            .ToArray();

        // Подтверждено вручную: Tctl/Tdie на этом CPU стабильно 0.00°C и с admin, и без —
        // это ограничение LHM для данного чипа, не вопрос прав. Не выдаём 0 за настоящую температуру.
        var tempSensor = cpuHw.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature);
        metrics.Temperature = tempSensor is null
            ? SensorReading.NotFound()
            : SensorReading.NotSupported();

        return metrics;
    }

    private MemoryMetrics BuildMemoryMetrics()
    {
        var memHw = _hardware.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Memory && h.Name == "Total Memory");
        if (memHw is null) return new MemoryMetrics();

        var used = memHw.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Data && s.Name == "Memory Used")?.Value ?? 0f;
        var available = memHw.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Data && s.Name == "Memory Available")?.Value ?? 0f;
        var load = memHw.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Load)?.Value ?? 0f;

        return new MemoryMetrics
        {
            UsedGB = used,
            TotalGB = used + available,
            UsedPercent = load,
        };
    }

    private List<DiskMetrics> BuildDiskMetrics(out SensorStatus sectionStatus)
    {
        var diskHardware = _hardware.Hardware.Where(h => h.HardwareType == HardwareType.Storage).ToList();

        // Подтверждено вручную: без admin LHM не enumerate'ит ни одного устройства Storage —
        // список пуст целиком, не просто без температуры. Поэтому статус на уровне секции.
        if (diskHardware.Count == 0)
        {
            sectionStatus = _isElevated ? SensorStatus.SensorNotFound : SensorStatus.RequiresAdministrator;
            return new List<DiskMetrics>();
        }

        sectionStatus = SensorStatus.Ok;
        var result = new List<DiskMetrics>();
        foreach (var disk in diskHardware)
        {
            var load = disk.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Load && s.Name == "Total Activity")?.Value ?? 0f;
            var tempSensor = disk.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature);

            result.Add(new DiskMetrics
            {
                Name = disk.Name,
                Type = ClassifyDiskType(disk.Identifier.ToString()),
                LoadPercent = load,
                Temperature = tempSensor?.Value is float t ? SensorReading.Ok(t) : SensorReading.NotFound(),
            });
        }
        return result;
    }

    private static string ClassifyDiskType(string identifier)
    {
        // LHM сам кодирует тип в Identifier: /nvme/, /ssd/, /hdd/ — проще и надёжнее
        // отдельного WMI-запроса MediaType.
        if (identifier.Contains("/nvme/")) return "NVMe SSD";
        if (identifier.Contains("/ssd/")) return "SATA SSD";
        if (identifier.Contains("/hdd/")) return "SATA HDD";
        return "Диск";
    }

    private List<NetworkMetrics> BuildNetworkMetrics()
    {
        var result = new List<NetworkMetrics>();
        // По требованию пользователя показываем только Wi-Fi — остальные адаптеры (Ethernet,
        // Bluetooth, vEthernet WSL) отфильтрованы, чтобы не занимать место в компактном виджете.
        var wifiAdapters = _hardware.Hardware.Where(h =>
            h.HardwareType == HardwareType.Network &&
            (h.Name.Contains("Wi-Fi") || h.Name.Contains("Беспровод") || h.Name.Contains("Wireless")));

        foreach (var nic in wifiAdapters)
        {
            var download = nic.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Throughput && s.Name.Contains("Download"))?.Value ?? 0f;
            var upload = nic.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Throughput && s.Name.Contains("Upload"))?.Value ?? 0f;

            result.Add(new NetworkMetrics
            {
                AdapterName = nic.Name,
                DownloadBytesPerSec = download,
                UploadBytesPerSec = upload,
                IsWireless = nic.Name.Contains("Беспровод") || nic.Name.Contains("Wi-Fi") || nic.Name.Contains("Wireless"),
            });
        }
        return result;
    }

    private List<GpuMetrics> BuildGpuMetrics()
    {
        var result = new List<GpuMetrics>();
        foreach (var gpu in _hardware.Hardware.Where(h =>
                     h.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel))
        {
            var load = gpu.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Load && s.Name == "GPU Core")?.Value ?? 0f;

            // Подтверждено вручную: NVIDIA (RTX 5070) отдаёт "GPU Core" temp корректно.
            // AMD iGPU НЕ имеет сенсора температуры ядра — только "GPU VR SoC" (VRM/SoC, не core).
            var coreTemp = gpu.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature && s.Name == "GPU Core");
            string label;
            SensorReading temp;
            if (coreTemp is not null)
            {
                label = "Core";
                temp = coreTemp.Value is float t ? SensorReading.Ok(t) : SensorReading.NotFound();
            }
            else
            {
                var vrSoc = gpu.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature && s.Name.Contains("VR SoC"));
                if (vrSoc is not null)
                {
                    label = "VR SoC";
                    temp = vrSoc.Value is float t ? SensorReading.Ok(t) : SensorReading.NotFound();
                }
                else
                {
                    label = "Темп.";
                    temp = SensorReading.NotSupported();
                }
            }

            // Подтверждено вручную: NVIDIA отдаёт один сенсор "GPU Package" — суммарная мощность
            // карты. AMD iGPU не имеет такого сенсора — только "GPU Core" + "GPU SoC" по отдельности,
            // складываем их сами. Это мощность видеокарты, НЕ потребление БП целиком.
            var powerSensors = gpu.Sensors.Where(s => s.SensorType == SensorType.Power).ToList();
            var packagePower = powerSensors.FirstOrDefault(s => s.Name == "GPU Package");
            SensorReading power;
            if (packagePower?.Value is float pkgWatts)
            {
                power = SensorReading.Ok(pkgWatts);
            }
            else if (powerSensors.Count > 0)
            {
                var sum = powerSensors.Sum(s => s.Value ?? 0f);
                power = SensorReading.Ok(sum);
            }
            else
            {
                power = SensorReading.NotSupported();
            }

            result.Add(new GpuMetrics
            {
                Name = gpu.Name,
                Vendor = gpu.HardwareType == HardwareType.GpuNvidia ? "NVIDIA" : gpu.HardwareType == HardwareType.GpuAmd ? "AMD" : "Intel",
                LoadPercent = load,
                Temperature = temp,
                PowerWatts = power,
                TemperatureLabel = label,
            });
        }
        return result;
    }

    public void Dispose()
    {
        _hardware.Dispose();
        _cpuClock.Dispose();
    }
}
