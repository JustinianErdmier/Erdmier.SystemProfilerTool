namespace Erdmier.SystemProfiler.Models;

/// <summary>Represents information about a system process.</summary>
public sealed class ProcessInfo
{
    /// <summary>The private memory size in megabytes.</summary>
    public required double PrivateMemoryMb { get; init; }

    /// <summary>The process identifier.</summary>
    public required int ProcessId { get; init; }

    /// <summary>The process name.</summary>
    public required string ProcessName { get; init; }

    /// <summary>The count of threads used by the process.</summary>
    public required int ThreadCount { get; init; }

    /// <summary>The total processor time.</summary>
    public TimeSpan TotalProcessorTime { get; private set; } = TimeSpan.Zero;

    /// <summary>The working set size in megabytes.</summary>
    public required double WorkingSetMb { get; init; }

    /// <summary>Updates the total processor time for the process.</summary>
    /// <param name="timeSpan">The amount of processor time to set as the total processor time for the process.</param>
    public void UpdateTotalProcessorTime(TimeSpan timeSpan) => TotalProcessorTime = timeSpan;
}
