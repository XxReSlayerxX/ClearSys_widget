# ClearSys_widget

Lightweight Windows widget for real-time CPU/GPU load and temperature monitoring, RAM usage, and FPS, featuring one-click cache cleaning to free up memory.

![ClearSys_widget overview](images/widget.png)

## Features

- CPU and GPU load and temperature in real time
- RAM usage
- FPS counter
- One-click cache cleaning to free up memory
- Configurable settings panel to choose exactly what you want to measure
- Transparency adjustment
- Sensors are only opened while enabled in Settings, and the widget pauses readings when it hibernates
- **Do Not Disturb mode:** the widget hides itself while you browse, and only reveals itself when you move the mouse near the arrow
- **Lock:** pins the widget in place and lets clicks pass through it. Click the lock again to restore the normal behavior

## Settings

Choose which metrics to display, adjust transparency, and customize the widget to your liking.

![ClearSys_widget settings](images/config.png)

## Comparison with RivaTuner

Side-by-side comparison of ClearSys_widget and RivaTuner.

![ClearSys_widget vs RivaTuner](images/comparativa.png)

## Requirements

- Windows 10/11 (64-bit)
- Run as administrator

## Download

Two versions are available:

| Version | Description | Download |
|---|---|---|
| Portable | No installation needed, just run it | [⬇ ClearSys_widget](https://github.com/XxReSlayerxX/ClearSys_widget/releases/download/Portable_V1.1/ClearSys_widget.exe) |
| Installer | Standard installation | [⬇ ClearSys_widget_install](https://github.com/XxReSlayerxX/ClearSys_widget/releases/download/Installer_V1.1/ClearSys_widget_install.exe) |
## About

This project was born out of curiosity to build a program from scratch using 100% AI (Claude, free version). It is inspired by the IObit widget, and it is also my first time using GitHub and Git version control.

I hope that if anyone uses it, they enjoy it!

## Dependencies

ClearSys_widget uses the following NuGet packages **internally**:

- [LibreHardwareMonitorLib](https://www.nuget.org/packages/LibreHardwareMonitorLib) v0.9.3 — CPU temperature readings
- [Microsoft.Diagnostics.Tracing.TraceEvent](https://www.nuget.org/packages/Microsoft.Diagnostics.Tracing.TraceEvent) v4.0.2 — FPS measurement

> **You don't need to install anything extra.** These libraries are already bundled inside the program. Just run the portable version or install it, whichever you prefer, and it will work right away.
