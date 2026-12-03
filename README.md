# ClearSys_widget

Lightweight Windows widget for real-time CPU/GPU load and temperature monitoring, RAM usage, and FPS, featuring one-click cache cleaning to free up memory.

## Features

- CPU and GPU load and temperature in real time
- RAM usage
- FPS counter
- One-click cache cleaning to free up memory
- Sensors are only opened while enabled in Settings, and the widget pauses readings when it hibernates

## Requirements

- Windows 10/11 (64-bit)
- **Administrator privileges** (requested through `app.manifest`)
- **[PawnIO](https://github.com/namazso/PawnIO.Setup)** driver, required to read the CPU temperature (the installer includes it)

## CPU temperature

CPU temperature is read with [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor), which relies on the **PawnIO** driver to access the processor registers:

```
ClearSys_widget
   └─ LibreHardwareMonitorLib
         └─ PawnIO (driver)
               └─ CPU registers
```

The sensor is chosen in this order of preference:

1. `CPU Package`
2. `Core (Tctl/Tdie)` / `Core (Tdie)` / `Core (Tctl)` / `Tctl/Tdie`
3. `Core Max`
4. `CPU Total`

If none of these exist, the highest valid value (between 0 and 150 °C) is used. `Distance to TjMax` sensors are ignored.

> **Note:** If PawnIO is not installed, the CPU temperature will show as unavailable (`-1`). The widget does not show an error, because the library simply finds no sensor values.

### Installing PawnIO manually

```powershell
winget install namazso.PawnIO
```

Or download it from the [PawnIO.Setup releases](https://github.com/namazso/PawnIO.Setup). Then restart the widget, or toggle **CPU (°C)** off and on in Settings.

## Troubleshooting

CPU temperature shows as unavailable:

1. Make sure PawnIO is installed.
2. Make sure the widget is running as administrator.
3. Check the diagnostic log at `%APPDATA%\ClearSys_widget\cpu_temp.log` (max. 60 lines). It records:
   - whether the app has administrator rights,
   - how many CPUs were detected,
   - every temperature sensor read.

If the log says `CPUs detected: 1` but there are no `Sensor:` lines (or all say `sin valor`), the driver is missing.

## Build

- NuGet package: `LibreHardwareMonitorLib`
- `CpuTemp.Iniciar()` must be called when the window is created, along with `Gpu.Iniciar()` and `Fps.Iniciar()`.
- Only one `CpuTemp` implementation can exist in the project.

## Credits

- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
- [PawnIO](https://github.com/namazso/PawnIO)