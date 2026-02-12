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
    public required TimeSpan TotalProcessorTime { get; init; }

    /// <summary>The working set size in megabytes.</summary>
    public required double WorkingSetMb { get; init; }
}
