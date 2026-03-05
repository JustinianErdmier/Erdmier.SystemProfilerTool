# System Profiler CLI

A cross-platform C# command-line application that profiles your machine's CPU and memory usage, featuring a rich terminal interface powered
by [Spectre.Console](https://spectreconsole.net/).

## Features

- **Real-time Monitoring** — Live-updating display showing CPU, memory, and top processes.
- **Visual Progress Bars** — Colour-coded indicators (green/yellow/red) based on utilisation thresholds.
- **Process Tracking** — Captures per-process memory usage, thread counts, and CPU time.
- **Configurable Sampling** — Set custom duration and sample rate via command-line options.
- **Detailed Logging** — Generates comprehensive plain-text reports with summary statistics.
- **Cross-platform** — Works on Windows, Linux, as well as macOS with platform-specific optimisations.

## Requirements

> For Version 0.1.0

- .NET 10.0 SDK or later

## Building

Navigate to the project directory:

```powershell
Set-Location ~\{path to project}\Erdmier.SystemProfilerTool\
```

Build, run, or publish the project:

```powershell
dotnet run -c Release --project .\Source\SystemProfiler\
```

```powershell
dotnet run -c Release --project .\Source\SystemProfiler\
```

```powershell
dotnet publish .\Source\SystemProfiler\ -c Release
```

The executable will be created at:

- **Windows**:
    - `bin\Release\net10.0\system-profiler.exe`
    - `\bin\Release\net10.0\win-x64\publish`
- **Linux/macOS**: `bin/Release/net10.0/system-profiler`

## Usage

Add the appropriate location to your PATH environment variable (ideally the published directory) or run the executable directly by navigating to the directory and appending the
executable extension.

```powershell
system-profiler [OPTIONS]
```

or

```powershell
.\system-profiler.exe [OPTIONS]
```

### Options

| Option                       | Description                           | Default |
|------------------------------|---------------------------------------|---------|
| `-d`, `--duration <SECONDS>` | Total duration to sample (in seconds) | `60`    |
| `-r`, `--rate <SECONDS>`     | Interval between samples (in seconds) | `2`     |
| `-h`, `--help`               | Display help information              |         |

### Examples

Profile for 60 seconds with default settings:

```powershell
dotnet run --project .\Source\SystemProfiler\
```

Profile for 30 seconds, sampling every second:

```powershell
dotnet run --project .\Source\SystemProfiler\ -- -d 30 -r 1
```

Display help:

```powershell
dotnet run --project .\Source\SystemProfiler\ -- --help
```

or

```powershell
dotnet run --project .\Source\SystemProfiler\ -- -?
```

## Terminal Output

<img width="1920" height="1032" alt="image" src="https://github.com/user-attachments/assets/37936267-8f17-4cc1-8fb2-3a5fc3bbbe43" />

## Log File Format

The generated log file contains:

1. **Header** — Generation timestamp, platform, and processor count
2. **Summary** — Min/avg/max statistics for CPU and memory usage
3. **Top Processes** — Aggregated statistics across all samples (top 15 by average memory)
4. **Detailed Samples** — Full breakdown of each sample including:
    - Timestamp
    - CPU and memory metrics
    - Top 10 processes with PID, working set, private memory, and thread count

## Dependencies

| Package                                                                                                       | Version | Purpose                                        |
|---------------------------------------------------------------------------------------------------------------|---------|------------------------------------------------|
| [Spectre.Console](https://www.nuget.org/packages/Spectre.Console)                                             | 0.49.1  | Rich terminal output, tables, and live display |
| [Spectre.Console.Cli](https://www.nuget.org/packages/Spectre.Console.Cli)                                     | 0.49.1  | Command-line argument parsing                  |
| [System.Diagnostics.PerformanceCounter](https://www.nuget.org/packages/System.Diagnostics.PerformanceCounter) | 8.0.0   | Windows performance counters                   |

## Troubleshooting

### Permission Errors

Some processes may not be accessible due to system permissions. The profiler gracefully skips these processes and continues sampling.

### Terminal Rendering Issues

If the live display doesn't render correctly, ensure your terminal supports ANSI escape codes. On Windows, use Windows Terminal with PowerShell 7+ for the best results.

### High Memory Usage in Log

If your log files are large, consider:

- Reducing the duration (`-d`)
- Increasing the sample rate interval (`-r`)

## Licence

MIT
