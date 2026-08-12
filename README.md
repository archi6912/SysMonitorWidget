# SysMonitorWidget

A lightweight always-on-top desktop widget for Windows that shows CPU, memory, GPU,
disk and network usage — including the **CPU/GPU temperatures that Task Manager does
not display**.

<p align="center">
  <img src="docs/screenshot-dark.png" alt="Dark theme" width="330">
  <img src="docs/screenshot-light.png" alt="Light theme" width="330">
</p>

## Features

- **Live metrics** — CPU (load, clock, temperature), memory, every GPU (NVIDIA and AMD),
  network throughput, and physical disks.
- **Temperatures and power draw** where the hardware exposes them, read through
  LibreHardwareMonitor.
- **Sparklines** with a fixed 0–100% scale for percentage metrics, a dashed warning
  threshold line, and a dot marking the current value.
- **Threshold warnings** — a row turns orange above 85 °C or 90% load.
- **Two-series network graph** — download and upload drawn in distinct colours, with
  the readout text colour-matched to each line.
- **Compact and expanded modes** — a narrow strip with just the key number, or full
  labels and detail.
- **Dark and light themes.**
- **English and Russian** interface.
- **Pick your metrics** — show or hide any section.
- **Pin on top** with a single click; the window is frameless and draggable.

All preferences persist to `%LocalAppData%\SysMonitorWidget\settings.json`.

## Install

Download `SysMonitorWidget-Setup.exe` from the [Releases](../../releases) page and run it.

The installer is self-contained — **no .NET runtime is required on the target machine**.
It installs per-user, so it does not ask for administrator rights, and it registers a
normal entry in *Apps & features* for clean removal. A "start with Windows" option is
offered during setup.

## Usage

Right-click the widget — or click the gear icon in the title bar — to open settings:
theme, language, compact mode, and which metrics to display. The pin icon toggles
always-on-top.

## Hardware notes

Sensor availability depends on your hardware and drivers, not on this app:

- **Disks** are only enumerated when running as administrator. Without elevation the
  disk section is simply empty.
- **AMD integrated GPUs** typically expose no core temperature sensor — only a
  "VR SoC" (voltage regulator) reading, which the widget labels honestly rather than
  presenting it as a core temperature.
- **Some Ryzen CPUs** report no usable Tctl/Tdie value through LibreHardwareMonitorLib
  regardless of elevation. CPU clock is therefore read via WMI and performance counters
  instead.

Resource usage is around 0.2% CPU when idle.

## Build from source

Requirements: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), Windows 10/11 x64.

```bash
git clone https://github.com/<your-account>/SysMonitorWidget.git
cd SysMonitorWidget/src/SysMonitorWidget
dotnet build -c Debug
```

To produce the single-file, self-contained executable:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

To build the installer you also need [Inno Setup 6](https://jrsoftware.org/isinfo.php)
(`winget install JRSoftware.InnoSetup`). Run the publish step first, then from the
repository root:

```bash
ISCC.exe installer.iss
```

The result lands in `dist/SysMonitorWidget-Setup.exe`.

## Tech

.NET 8 · WPF · MVVM (CommunityToolkit.Mvvm) · LibreHardwareMonitorLib · Inno Setup.

Graphs are drawn with plain WPF shapes rather than a charting library, to keep the
widget small and cheap to run.

## License

[MIT](LICENSE). Third-party components and their licenses are listed in
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
