namespace Erdmier.SystemProfiler.Commands.Profile;

/// <summary>Represents a command responsible for managing and executing a system profiling operation.</summary>
/// <remarks>
///     The <c>ProfileCommand</c> handles the execution of profiling tasks, including validating the output directory, running the profiling process, and writing results to the
///     appropriate location. It provides structured feedback to the user via console messages during the operation.
/// </remarks>
[ UsedImplicitly ]
public sealed class ProfileCommand : AsyncCommand<ProfileCommandSettings>
{
    /// <inheritdoc />
    public override async Task<int> ExecuteAsync(CommandContext context, ProfileCommandSettings settings, CancellationToken cancellationToken)
    {
        // Ensure the directory exists
        string? directory = Path.GetDirectoryName(ProfileCommandSettings.DirectoryPath);

        if (!string.IsNullOrEmpty(directory)
            && !Directory.Exists(directory))
        {
            try
            {
                Directory.CreateDirectory(directory);
            }
            catch (Exception exception)
            {
                // AnsiConsole.MarkupLine(value: $"[red]Error:[/] Couldn't create the directory '[yellow]{directory}[/]': {ex.Message}");

                AnsiConsole.WriteException(exception);

                return 1;
            }
        }

        AnsiConsole.Clear();

        // Display header
        Rule rule = new Rule(title: "[bold blue]System Profiler[/]").RuleStyle(style: "blue");

        AnsiConsole.Write(rule);
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine(format: "[grey]Starting profiler... Press [bold yellow]Ctrl+C[/] to stop early.[/]");
        AnsiConsole.WriteLine();

        try
        {
            await RunProfiler(settings, cancellationToken);

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"[green]✓[/] Profiling complete. Results saved to: [link]{ProfileCommandSettings.GetGeneratedFilePath()}[/]");

            return 0;
        }
        catch (Exception exception)
        {
            AnsiConsole.WriteException(exception);

            return 1;
        }
    }

    private static async Task RunProfiler(ProfileCommandSettings settings, CancellationToken cancellationToken)
    {
        int durationSeconds = settings.Duration;
        int rateSeconds     = settings.Rate;

        List<SystemSample> samples     = [];
        Stopwatch          stopwatch   = Stopwatch.StartNew();
        TimeSpan           endTime     = TimeSpan.FromSeconds(durationSeconds);
        int                sampleCount = 0;

        // Initialise the CPU monitor (platform-specific)
        using CpuMonitor cpuMonitor = new();

        // Allow initial reading to settle
        cpuMonitor.GetCpuUsage();

        await Task.Delay(millisecondsDelay: 500, cancellationToken);

        string platform = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "Windows" : RuntimeInformation.IsOSPlatform(OSPlatform.Linux) ? "Linux" : "macOS";

        Grid infoGrid = new Grid().Width(width: 50)
                                  .AddColumns(count: 2)
                                  .AddRow("[grey]User:[/]", $"[white]{Environment.UserName}[/]")
                                  .AddRow("[grey]Machine:[/]", $"[white]{Environment.MachineName}[/]")
                                  .AddRow("[grey]Platform:[/]", $"[white]{platform}[/]")
                                  .AddRow("[grey]Processors:[/]", $"[white]{Environment.ProcessorCount}[/]")
                                  .AddRow("[grey]Duration:[/]", $"[white]{settings.Duration} seconds[/]")
                                  .AddRow("[grey]Sample Rate:[/]", $"[white]Every {settings.Rate} second(s)[/]");

        // Create a live display table
        Table metricsTable = new Table().Border(TableBorder.Rounded)
                                        .BorderColor(Color.Grey)
                                        .AddColumn(new TableColumn(header: "[bold]Metric[/]").Width(width: 25))
                                        .AddColumn(new TableColumn(header: "[bold]Value[/]").Centered()
                                                                                            .Width(width: 25))
                                        .AddColumn(new TableColumn(header: "[bold]Status[/]").Centered()
                                                                                             .Width(width: 25));

        Grid layoutGrid = new Grid().Expand()
                                    .AddColumns(new GridColumn(), new GridColumn().Alignment(Justify.Right))
                                    .AddRow(infoGrid, Align.Center(metricsTable));

        await AnsiConsole.Live(layoutGrid)
                         .AutoClear(enabled: false)
                         .Overflow(VerticalOverflow.Ellipsis)
                         .StartAsync(async ctx =>
                         {
                             while (stopwatch.Elapsed < endTime)
                             {
                                 cancellationToken.ThrowIfCancellationRequested();

                                 sampleCount++;

                                 SystemSample sample = CollectSample(sampleCount, cpuMonitor);

                                 samples.Add(sample);

                                 // Update the live table
                                 UpdateTable(metricsTable, sample, stopwatch.Elapsed, endTime);

                                 ctx.Refresh();

                                 // Wait for the next interval (accounting for collection time)
                                 TimeSpan nextSampleTime = TimeSpan.FromSeconds(sampleCount * rateSeconds);
                                 TimeSpan waitTime       = nextSampleTime - stopwatch.Elapsed;

                                 if (waitTime             > TimeSpan.Zero
                                     && stopwatch.Elapsed < endTime)
                                 {
                                     await Task.Delay(waitTime, cancellationToken);
                                 }
                             }

                             // Update the table once more to get a final sample and set the live table to 100%.
                             SystemSample finalSample = CollectSample(sampleCount + 1, cpuMonitor);

                             samples.Add(finalSample);

                             UpdateTable(metricsTable, finalSample, stopwatch.Elapsed, endTime, isFinalUpdate: true);
                         });

        AnsiConsole.WriteLine();

        Rule rule = new Rule().RuleStyle(style: "blue");

        AnsiConsole.Write(rule);
        AnsiConsole.WriteLine();

        // Show final summary
        DisplaySummary(samples);

        // Write results to the log file
        WriteLogFile(samples);
    }

    private static void UpdateTable(Table table, SystemSample sample, TimeSpan elapsed, TimeSpan total, bool isFinalUpdate = false)
    {
        table.Rows.Clear();

        double progress = isFinalUpdate ? 100 : elapsed.TotalSeconds / total.TotalSeconds * 100;

        string cpuColour = sample.OverallCpuPercent switch
        {
            > 80  => "red",
            > 50  => "yellow",
            var _ => "green"
        };

        string memColour = sample.MemoryUsagePercent switch
        {
            > 80  => "red",
            > 50  => "yellow",
            var _ => "green"
        };

        table.AddRow("[blue]Sample[/]", $"#{sample.SampleNumber}", $"[grey]{sample.Timestamp:HH:mm:ss}[/]")
             .AddRow("[blue]Progress[/]", $"{progress:F0}%", CreateProgressBar(progress))
             .AddRow("[blue]CPU[/]", $"[{cpuColour}]{sample.OverallCpuPercent:F1}%[/]", CreateProgressBar(sample.OverallCpuPercent, cpuColour))
             .AddRow("[blue]Memory[/]", $"[{memColour}]{sample.UsedMemoryMb:F0} / {sample.TotalMemoryMb:F0} MB[/]", CreateProgressBar(sample.MemoryUsagePercent, memColour));

        // Add top 3 processes
        table.AddRow("[grey bold]Top Processes ───────────[/]", "[grey bold]─────────────────────────[/]", "[grey bold]─────────────────────────[/]");

        int rank = 1;

        foreach (ProcessInfo proc in sample.Processes.Take(count: 3))
        {
            string medal = rank switch
            {
                1     => "(1)",
                2     => "(2)",
                3     => "(3)",
                var _ => "  "
            };

            table.AddRow($"{medal} [white]{proc.ProcessName.Truncate(maxLength: 20)}[/]", $"[grey]{proc.WorkingSetMb:F0} MB[/]", $"[grey]{proc.ThreadCount} threads[/]");

            rank++;
        }
    }

    private static string CreateProgressBar(double percentage, string colour = "blue")
    {
        int filled = (int)(percentage / 5);
        int empty  = 20 - filled;

        filled = Math.Max(val1: 0, Math.Min(val1: 20, filled));
        empty  = Math.Max(val1: 0, Math.Min(val1: 20, empty));

        return $"[{colour}]{new string(c: '█', filled)}[/][grey]{new string(c: '░', empty)}[/]";
    }

    private static void DisplaySummary(List<SystemSample> samples)
    {
        if (samples.Count == 0)
        {
            return;
        }

        Table summaryTable = new Table().Border(TableBorder.Rounded)
                                        .BorderColor(Color.Blue)
                                        .Title(text: "[bold blue]Summary[/]")
                                        .AddColumn(new TableColumn(header: "[bold]Metric[/]"))
                                        .AddColumn(new TableColumn(header: "[bold]Min[/]").Centered())
                                        .AddColumn(new TableColumn(header: "[bold]Avg[/]").Centered())
                                        .AddColumn(new TableColumn(header: "[bold]Max[/]").Centered());

        (UsageStats Cpu, UsageStats Memory) summaryStats = GetUsageSummaryStats(samples);

        summaryTable.AddRow("[blue]CPU Usage[/]", $"{summaryStats.Cpu.Min:F1}%", $"[yellow]{summaryStats.Cpu.Average:F1}%[/]", $"[red]{summaryStats.Cpu.Max:F1}%[/]")
                    .AddRow("[blue]Memory Usage[/]", $"{summaryStats.Memory.Min:F1}%", $"[yellow]{summaryStats.Memory.Average:F1}%[/]", $"[red]{summaryStats.Memory.Max:F1}%[/]");

        // Top processes table
        List<(string Name, double AvgMemoryMB, double MaxMemoryMB, double AvgThreads)> processStats = GetTopProcessStats(samples, takeCount: 10);

        Table processTable = new Table().Border(TableBorder.Rounded)
                                        .BorderColor(Color.Green)
                                        .Title(text: "[bold green]Top Processes by Memory[/]")
                                        .AddColumn(new TableColumn(header: "[bold]Process[/]"))
                                        .AddColumn(new TableColumn(header: "[bold]Avg Memory[/]").RightAligned())
                                        .AddColumn(new TableColumn(header: "[bold]Max Memory[/]").RightAligned())
                                        .AddColumn(new TableColumn(header: "[bold]Avg Threads[/]").Centered());

        foreach ((string Name, double AvgMemoryMB, double MaxMemoryMB, double AvgThreads) proc in processStats)
        {
            processTable.AddRow($"[white]{proc.Name.Truncate(maxLength: 25)}[/]", $"{proc.AvgMemoryMB:F1} MB", $"[yellow]{proc.MaxMemoryMB:F1} MB[/]", $"{proc.AvgThreads:F0}");
        }

        Grid layoutGrid = new Grid().Expand()
                                    .AddColumns(count: 2)
                                    .AddRow(summaryTable.Centered(), processTable.Centered());

        AnsiConsole.Write(Align.Center(layoutGrid));
        AnsiConsole.WriteLine();
    }

    private static SystemSample CollectSample(int sampleNumber, CpuMonitor cpuMonitor)
    {
        DateTime  timestamp = DateTime.Now;
        Process[] processes = Process.GetProcesses();

        // Get CPU usage from a platform-specific monitor
        double cpuUsage = cpuMonitor.GetCpuUsage();

        // Get memory information
        (double TotalMB, double UsedMB, double AvailableMB, double UsagePercent) memoryInfo = GetMemoryInfo();

        // Get per-process information
        List<ProcessInfo> processInfos = [];

        foreach (Process proc in processes)
        {
            try
            {
                ProcessInfo info = new()
                {
                    ProcessId       = proc.Id,
                    ProcessName     = proc.ProcessName,
                    WorkingSetMb    = proc.WorkingSet64        / (1024.0 * 1024.0),
                    PrivateMemoryMb = proc.PrivateMemorySize64 / (1024.0 * 1024.0),
                    ThreadCount     = proc.Threads.Count
                };

                try
                {
                    info.UpdateTotalProcessorTime(proc.TotalProcessorTime);
                }
                catch
                {
                    // Skip processes that which can't access
                }

                processInfos.Add(info);
            }
            catch
            {
                // Skip processes that which can't access
            }
            finally
            {
                proc.Dispose();
            }
        }

        processInfos = processInfos.OrderByDescending(p => p.WorkingSetMb)
                                   .ToList();

        return new SystemSample(processInfos)
        {
            SampleNumber       = sampleNumber,
            Timestamp          = timestamp,
            OverallCpuPercent  = cpuUsage,
            TotalMemoryMb      = memoryInfo.TotalMB,
            UsedMemoryMb       = memoryInfo.UsedMB,
            AvailableMemoryMb  = memoryInfo.AvailableMB,
            MemoryUsagePercent = memoryInfo.UsagePercent
        };
    }

    private static (double TotalMB, double UsedMB, double AvailableMB, double UsagePercent) GetMemoryInfo()
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return GetWindowsMemoryInfo();
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                return GetLinuxMemoryInfo();
            }

            GCMemoryInfo gcInfo  = GC.GetGCMemoryInfo();
            double       totalMb = gcInfo.TotalAvailableMemoryBytes / (1024.0 * 1024.0);

            return (totalMb, 0, totalMb, 0);
        }
        catch
        {
            return (0, 0, 0, 0);
        }
    }

    private static (double TotalMB, double UsedMB, double AvailableMB, double UsagePercent) GetWindowsMemoryInfo()
    {
        try
        {
#pragma warning disable CA1416
            using PerformanceCounter availableBytesCounter = new(categoryName: "Memory", counterName: "Available MBytes");
            double                   availableMb           = availableBytesCounter.NextValue();
#pragma warning restore CA1416

            GCMemoryInfo gcInfo  = GC.GetGCMemoryInfo();
            double       totalMb = gcInfo.TotalAvailableMemoryBytes / (1024.0 * 1024.0);

            double usedMb       = totalMb - availableMb;
            double usagePercent = totalMb > 0 ? Math.Round(usedMb / totalMb * 100, digits: 1) : 0;

            return (totalMb, usedMb, availableMb, usagePercent);
        }
        catch
        {
            GCMemoryInfo gcInfo  = GC.GetGCMemoryInfo();
            double       totalMb = gcInfo.TotalAvailableMemoryBytes / (1024.0 * 1024.0);

            return (totalMb, 0, totalMb, 0);
        }
    }

    private static (double TotalMB, double UsedMB, double AvailableMB, double UsagePercent) GetLinuxMemoryInfo()
    {
        string[]                 lines   = File.ReadAllLines(path: "/proc/meminfo");
        Dictionary<string, long> memInfo = new();

        foreach (string line in lines)
        {
            string[] parts = line.Split(separator: ':', StringSplitOptions.TrimEntries);

            if (parts.Length != 2)
            {
                continue;
            }

            string key = parts[0];

            string[] valueParts = parts[1]
                .Split(separator: ' ', StringSplitOptions.RemoveEmptyEntries);

            if (valueParts.Length > 0
                && long.TryParse(valueParts[0], out long value))
            {
                memInfo[key] = value;
            }
        }

        double totalKb     = memInfo.GetValueOrDefault(key: "MemTotal", defaultValue: 0);
        double availableKb = memInfo.GetValueOrDefault(key: "MemAvailable", defaultValue: 0);
        double usedKb      = totalKb - availableKb;

        double totalMb     = totalKb     / 1024.0;
        double availableMb = availableKb / 1024.0;
        double usedMb      = usedKb      / 1024.0;

        double usagePercent = totalKb > 0 ? Math.Round(usedKb / totalKb * 100, digits: 1) : 0;

        return (totalMb, usedMb, availableMb, usagePercent);
    }

    private static void WriteLogFile(List<SystemSample> samples)
    {
        DateTime generatedTime = DateTime.Now;

        StringBuilder sb = new();

        sb.AppendLine(value: "================================================================================")
          .AppendLine(value: "                           SYSTEM PROFILE REPORT")
          .AppendLine(value: "================================================================================")
          .AppendLine()
          .AppendLine($"User: {Environment.UserName}")
          .AppendLine($"Machine: {Environment.MachineName}")
          .AppendLine($"Generated: {generatedTime:yyyy-MM-dd HH:mm:ss}")
          .AppendLine($"Platform: {RuntimeInformation.OSDescription}")
          .AppendLine($"Processors: {Environment.ProcessorCount}")
          .AppendLine($"Total Samples: {samples.Count}");

        if (samples.Count > 0)
        {
            sb.AppendLine($"Duration: {samples.First().Timestamp:HH:mm:ss} - {samples.Last().Timestamp:HH:mm:ss}");
        }

        sb.AppendLine();

        if (samples.Count == 0)
        {
            sb.AppendLine(value: "No samples collected.");

            File.WriteAllText(ProfileCommandSettings.DefineGeneratedFilePath(generatedTime), sb.ToString());

            return;
        }

        sb.AppendLine(value: "--------------------------------------------------------------------------------")
          .AppendLine(value: "SUMMARY")
          .AppendLine(value: "--------------------------------------------------------------------------------");

        (UsageStats Cpu, UsageStats Memory) summaryStats = GetUsageSummaryStats(samples);

        sb.AppendLine($"CPU Usage:    Min: {summaryStats.Cpu.Min:F1}%   Avg: {summaryStats.Cpu.Average:F1}%   Max: {summaryStats.Cpu.Max:F1}%")
          .AppendLine($"Memory Usage: Min: {summaryStats.Memory.Min:F1}%   Avg: {summaryStats.Memory.Average:F1}%   Max: {summaryStats.Memory.Max:F1}%")
          .AppendLine();

        List<(string Name, double AvgMemoryMB, double MaxMemoryMB, double AvgThreads)> processStats = GetTopProcessStats(samples, takeCount: 15);

        sb.AppendLine(value: "--------------------------------------------------------------------------------")
          .AppendLine(value: "TOP PROCESSES (by average memory usage)")
          .AppendLine(value: "--------------------------------------------------------------------------------")
          .AppendLine($"{"Process",-30} {"Avg Memory",-15} {"Max Memory",-15} {"Avg Threads",-12}")
          .AppendLine(new string(c: '-', count: 80));

        foreach ((string Name, double AvgMemoryMB, double MaxMemoryMB, double AvgThreads) proc in processStats)
        {
            sb.AppendLine($"{proc.Name,-30} {proc.AvgMemoryMB,10:F1} MB   {proc.MaxMemoryMB,10:F1} MB   {proc.AvgThreads,8:F0}");
        }

        sb.AppendLine()
          .AppendLine(value: "================================================================================")
          .AppendLine(value: "DETAILED SAMPLES")
          .AppendLine(value: "================================================================================");

        foreach (SystemSample sample in samples)
        {
            sb.AppendLine()
              .AppendLine($"--- Sample {sample.SampleNumber} at {sample.Timestamp:yyyy-MM-dd HH:mm:ss.fff} ---")
              .AppendLine()
              .AppendLine($"CPU Usage: {sample.OverallCpuPercent:F1}%")
              .AppendLine($"Memory: {sample.UsedMemoryMb:F0} MB used / {sample.TotalMemoryMb:F0} MB total ({sample.MemoryUsagePercent:F1}%)")
              .AppendLine($"Available Memory: {sample.AvailableMemoryMb:F0} MB")
              .AppendLine()
              .AppendLine(value: "Top 10 Processes by Memory:")
              .AppendLine($"  {"PID",-8} {"Process",-25} {"Working Set",-15} {"Private Mem",-15} {"Threads",-8}")
              .AppendLine($"  {new string(c: '-', count: 74)}");

            foreach (ProcessInfo proc in sample.Processes.Take(count: 10))
            {
                sb.AppendLine($"  {proc.ProcessId,-8} {proc.ProcessName,-25} {proc.WorkingSetMb,10:F1} MB   {proc.PrivateMemoryMb,10:F1} MB   {proc.ThreadCount,-8}");
            }
        }

        File.WriteAllText(ProfileCommandSettings.DefineGeneratedFilePath(generatedTime), sb.ToString());
    }

    private static List<(string Name, double AvgMemoryMB, double MaxMemoryMB, double AvgThreads)> GetTopProcessStats(List<SystemSample> samples, int takeCount)
    {
        return samples.SelectMany(s => s.Processes)
                      .GroupBy(p => p.ProcessName)
                      .Select(g => (
                                       Name: g.Key,
                                       AvgMemoryMB: g.Average(p => p.WorkingSetMb),
                                       MaxMemoryMB: g.Max(p => p.WorkingSetMb),
                                       AvgThreads: g.Average(p => p.ThreadCount)
                                   ))
                      .OrderByDescending(p => p.AvgMemoryMB)
                      .Take(takeCount)
                      .ToList();
    }

    private static (UsageStats Cpu, UsageStats Memory) GetUsageSummaryStats(List<SystemSample> samples)
    {
        UsageStats cpuStats = new(samples.Min(s => s.OverallCpuPercent),
                                  samples.Average(s => s.OverallCpuPercent),
                                  samples.Max(s => s.OverallCpuPercent));

        UsageStats memoryStats = new(samples.Min(s => s.MemoryUsagePercent),
                                     samples.Average(s => s.MemoryUsagePercent),
                                     samples.Max(s => s.MemoryUsagePercent));

        return (cpuStats, memoryStats);
    }

    private readonly record struct UsageStats(double Min, double Average, double Max);
}
