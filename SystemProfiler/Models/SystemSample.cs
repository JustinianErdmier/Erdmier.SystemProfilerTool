namespace Erdmier.SystemProfiler.Models;

/// <summary>Represents a snapshot of the system's state at a specific time, including memory and CPU usage statistics along with a list of running processes.</summary>
public sealed class SystemSample
{
    private readonly List<ProcessInfo> _processes;

    /// <summary>Initialises a new instance of the <see cref="SystemSample" /> class.</summary>
    public SystemSample(List<ProcessInfo> processes) => _processes = processes;

    /// <summary>The amount of available memory in megabytes when the system snapshot was taken.</summary>
    public required double AvailableMemoryMb { get; init; }

    /// <summary>The percentage of total memory used by the system when the snapshot was taken.</summary>
    public required double MemoryUsagePercent { get; init; }

    /// <summary>The overall CPU utilisation rate of the system when the snapshot was taken.</summary>
    public required double OverallCpuPercent { get; init; }

    /// <summary>The collection of <see cref="ProcessInfo" /> representing the processes active on the system when the snapshot was captured.</summary>
    public IReadOnlyList<ProcessInfo> Processes => _processes.AsReadOnly();

    /// <summary>The sequential identifier for the system snapshot, indicating its position within a series of collected samples.</summary>
    public required int SampleNumber { get; init; }

    /// <summary>The date and time when the system snapshot was taken.</summary>
    public required DateTime Timestamp { get; init; }

    /// <summary>The total physical memory of the system in megabytes when the snapshot was taken.</summary>
    public required double TotalMemoryMb { get; init; }

    /// <summary>The amount of memory in megabytes that was in use when the system snapshot was taken.</summary>
    public required double UsedMemoryMb { get; init; }
}
