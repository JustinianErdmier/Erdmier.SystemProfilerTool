namespace Erdmier.SystemProfiler.Services;

/// <summary>Provides functionality to monitor CPU utilisation across different operating systems (Windows, Linux) using a mix of system-specific and custom metrics.</summary>
/// <remarks>
///     This class leverages platform-specific APIs to retrieve CPU usage statistics. On Windows, it uses performance counters. On Linux, it reads the `/proc/stat` file. When
///     neither approach is available, it estimates CPU usage based on active processes.
/// </remarks>
public sealed class CpuMonitor : IDisposable
{
    private readonly PerformanceCounter? _cpuCounter;

    private bool _disposed;

    private double _lastCpuIdle;

    private double _lastCpuTotal;

    /// <summary>Initialises a new instance of the <see cref="CpuMonitor" /> class.</summary>
    public CpuMonitor()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return;
        }

        try
        {
            _cpuCounter = new PerformanceCounter(categoryName: "Processor", counterName: "% Processor Time", instanceName: "_Total");

            _cpuCounter.NextValue();
        }
        catch
        {
            _cpuCounter = null;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _cpuCounter?.Dispose();
    }

    /// <summary>Retrieves the current CPU usage percentage across all cores, using platform-specific APIs or custom estimation methods when necessary.</summary>
    /// <returns>The CPU usage as a percentage, represented as a double. Returns 0 if the retrieval process fails.</returns>
    public double GetCpuUsage()
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return GetWindowsCpuUsage();
            }

            return RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? GetLinuxCpuUsage() : EstimateCpuFromProcesses();
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>Retrieves the current CPU usage percentage on a Windows system using performance counters.</summary>
    /// <returns>
    ///     The CPU usage as a percentage, represented as a double. If the performance counter is unavailable, or an error occurs, it returns an estimated value calculated based on
    ///     active processes.
    /// </returns>
    private double GetWindowsCpuUsage()
    {
        if (_cpuCounter is null)
        {
            return EstimateCpuFromProcesses();
        }

        try
        {
#pragma warning disable CA1416
            float value = _cpuCounter.NextValue();
#pragma warning restore CA1416

            return Math.Round(value, digits: 1);
        }
        catch
        {
            return EstimateCpuFromProcesses();
        }
    }

    /// <summary>Retrieves the CPU utilisation percentage for a Linux operating system based on data in the `/proc/stat` file.</summary>
    /// <returns>The CPU utilisation as a percentage, or 0 if the data cannot be retrieved or calculated.</returns>
    private double GetLinuxCpuUsage()
    {
        if (!File.Exists(path: "/proc/stat"))
        {
            return 0;
        }

        string[] lines   = File.ReadAllLines(path: "/proc/stat");
        string?  cpuLine = lines.FirstOrDefault(l => l.StartsWith(value: "cpu "));

        if (cpuLine is null)
        {
            return 0;
        }

        string[] parts = cpuLine.Split(separator: ' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 5)
        {
            return 0;
        }

        double user   = double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
        double nice   = double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
        double system = double.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);
        double idle   = double.Parse(parts[4], System.Globalization.CultureInfo.InvariantCulture);
        double ioWait = parts.Length > 5 ? double.Parse(parts[5], System.Globalization.CultureInfo.InvariantCulture) : 0;

        double total     = user + nice + system + idle + ioWait;
        double idleTotal = idle + ioWait;

        if (_lastCpuTotal is 0)
        {
            _lastCpuTotal = total;
            _lastCpuIdle  = idleTotal;

            return 0;
        }

        double totalDelta = total     - _lastCpuTotal;
        double idleDelta  = idleTotal - _lastCpuIdle;

        _lastCpuTotal = total;
        _lastCpuIdle  = idleTotal;

        if (totalDelta is 0)
        {
            return 0;
        }

        return Math.Round((1.0 - idleDelta / totalDelta) * 100, digits: 1);
    }

    /// <summary>Estimates the CPU utilisation based on the count of active processes in the system.</summary>
    /// <returns>A double representing the estimated CPU utilisation as a percentage (between 0 and 100).</returns>
    private static double EstimateCpuFromProcesses()
    {
        try
        {
            Process[] processes = Process.GetProcesses();

            int activeCount = processes.Count(p =>
            {
                try
                {
                    return p.Threads.Count > 0;
                }
                catch
                {
                    return false;
                }
                finally
                {
                    p.Dispose();
                }
            });

            int cpuCount = Environment.ProcessorCount;

            return Math.Min(val1: 100, Math.Round(activeCount / (double)(cpuCount * 10) * 100, digits: 1));
        }
        catch
        {
            return 0;
        }
    }
}
