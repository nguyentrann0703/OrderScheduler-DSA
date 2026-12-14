using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.DataGen;
using OrderScheduler.Core.IO;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Core.Benchmark;

public sealed record BenchmarkSummary(string ScalingCsvPath, string QualityCsvPath, string RawCsvPath, string MetadataPath);

public static class BenchmarkRunner
{
#if DEBUG
    private const string Configuration = "Debug";
#else
    private const string Configuration = "Release";
#endif
    public const int DefaultSeed = 20261215;
    public static readonly int[] DefaultScalingSizes = { 100, 500, 1000, 2000, 5000, 10000, 25000, 50000, 100000 };
    private static readonly UTF8Encoding Utf8NoBom = new(false);
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static BenchmarkSummary RunAll(string outputDir, string dataDir, int[]? scalingSizes = null,
        int linearScanMaxN = 25000, int repeats = 5, int seed = DefaultSeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDir);
        if (repeats <= 0) throw new ArgumentOutOfRangeException(nameof(repeats));
        if (linearScanMaxN < 0) throw new ArgumentOutOfRangeException(nameof(linearScanMaxN));
        int[] sizes = scalingSizes ?? DefaultScalingSizes;
        if (sizes.Length == 0 || sizes.Any(n => n <= 0) || !sizes.SequenceEqual(sizes.Distinct().OrderBy(n => n)))
            throw new ArgumentOutOfRangeException(nameof(scalingSizes), "Cỡ dữ liệu phải dương và tăng dần.");
        // Validate quality inputs before spending time on measurement.
        string quality = RunQualityComparison(dataDir);
        Directory.CreateDirectory(outputDir);
        var summary = new BenchmarkSummary(Path.Combine(outputDir, "benchmark_scaling.csv"), Path.Combine(outputDir, "benchmark_quality.csv"),
            Path.Combine(outputDir, "benchmark_raw.csv"), Path.Combine(outputDir, "benchmark_metadata.json"));
        DateTimeOffset started = DateTimeOffset.UtcNow;
        string sha = Command("git", "-C", AppContext.BaseDirectory, "rev-parse", "HEAD");
        string sourceStatus = Command("git", "-C", AppContext.BaseDirectory, "status", "--porcelain");
        WarmUpJit(seed);
        var raw = new StringBuilder("N,Algorithm,Strategy,Run,Status,ElapsedMs,Seed\n");
        string scaling = RunScaling(sizes, linearScanMaxN, repeats, seed, raw);
        File.WriteAllText(summary.ScalingCsvPath, scaling, Utf8NoBom);
        File.WriteAllText(summary.QualityCsvPath, quality, Utf8NoBom);
        File.WriteAllText(summary.RawCsvPath, raw.ToString(), Utf8NoBom);
        var metadata = new
        {
            measurement = "Elapsed wall time of Schedule only", seed, sha, sourceStatus,
            startedUtc = started, finishedUtc = DateTimeOffset.UtcNow,
            os = RuntimeInformation.OSDescription, architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            cpu = OperatingSystem.IsMacOS() ? Command("sysctl", "-n", "machdep.cpu.brand_string") : LinuxValue("/proc/cpuinfo", "model name"),
            ramBytes = OperatingSystem.IsMacOS() ? Command("sysctl", "-n", "hw.memsize") : LinuxValue("/proc/meminfo", "MemTotal"),
            logicalProcessors = Environment.ProcessorCount, sdk = Command("dotnet", "--version"), runtime = RuntimeInformation.FrameworkDescription,
            configuration = Configuration, sizes, linearScanMaxN, heapRuns = repeats,
            linearRuns = "repeats for n < 10000, min(repeats,3) otherwise", linearStopThresholdMs = 5000,
            warmup = "3 rounds x 40 schedules per algorithm on n=300, plus 2 schedules per measured batch",
            timer = "Stopwatch", stopwatchFrequency = Stopwatch.Frequency, stopwatchHighResolution = Stopwatch.IsHighResolution
        };
        File.WriteAllText(summary.MetadataPath, JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }), Utf8NoBom);
        return summary;
    }

    private static void WarmUpJit(int seed)
    {
        var orders = OrderDataGenerator.Generate(300, seed);
        IScheduler[] schedulers = { new HeapScheduler(SchedulingStrategy.HighestPriorityFirst), new LinearScanScheduler(SchedulingStrategy.HighestPriorityFirst) };
        for (int round = 0; round < 3; round++)
            for (int i = 0; i < 40; i++)
                foreach (var scheduler in schedulers) scheduler.Schedule(orders);
    }

    private static string RunScaling(int[] sizes, int linearScanMaxN, int repeats, int seed, StringBuilder raw)
    {
        var sb = new StringBuilder("N,InputType,Algorithm,Strategy,Runs,Status,AvgMs,MedianMs,GrowthVsPrev,MatchesHeap,AvgWaitingTime,LateCount,MaxLateness\n");
        var previous = new Dictionary<string, double>(StringComparer.Ordinal);
        bool linearExceeded = false;
        foreach (int n in sizes)
        {
            var orders = OrderDataGenerator.Generate(n, seed);
            var heap = Measure(new HeapScheduler(SchedulingStrategy.HighestPriorityFirst), orders, repeats, seed, raw);
            AppendScaling(sb, n, heap.Last, repeats, heap.Avg, heap.Median, previous);
            if (n > linearScanMaxN || linearExceeded)
            {
                string status = n > linearScanMaxN ? "Skipped_MaxN" : "Skipped_TimeLimit";
                sb.Append($"{n},Dynamic_Random,LinearScanScheduler,Priority,0,{status},,,,N/A,,,\n");
                raw.Append($"{n},LinearScanScheduler,Priority,0,{status},,{seed}\n");
                continue;
            }
            int runs = n >= 10000 ? Math.Min(repeats, 3) : repeats;
            var linear = Measure(new LinearScanScheduler(SchedulingStrategy.HighestPriorityFirst), orders, runs, seed, raw);
            if (!ScheduleComparison.AreEquivalent(heap.Last, linear.Last))
                throw new InvalidOperationException($"Heap và quét tuyến tính lệch tại n={n}.");
            AppendScaling(sb, n, linear.Last, runs, linear.Avg, linear.Median, previous);
            if (linear.Avg > 5000) linearExceeded = true;
        }
        return sb.ToString();
    }

    private static string RunQualityComparison(string dataDir)
    {
        var sb = new StringBuilder("Dataset,N,Strategy,Algorithm,AvgWaitingTime,MaxLateness,TotalLateness,LateCount,OnTimeRatePct,Makespan\n");
        foreach (string file in new[] { "01_standard_4_orders.csv", "02_dynamic_5_orders.csv" })
        {
            var orders = CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, file));
            foreach (var strategy in Enum.GetValues<SchedulingStrategy>())
            {
                var r = new HeapScheduler(strategy).Schedule(orders);
                if (!ScheduleComparison.AreEquivalent(r, new LinearScanScheduler(strategy).Schedule(orders)))
                    throw new InvalidOperationException($"Lệch lịch chất lượng: {file}/{strategy}.");
                double onTime = r.TotalOrders == 0 ? 100 : (r.TotalOrders - r.LateCount) * 100.0 / r.TotalOrders;
                sb.Append(string.Format(Inv, "{0},{1},{2},{3},{4:G17},{5},{6},{7},{8:G17},{9}\n",
                    Path.GetFileNameWithoutExtension(file), r.TotalOrders, r.StrategyName, r.AlgorithmName,
                    r.AverageWaitingTime, r.MaxLateness, r.TotalLateness, r.LateCount, onTime, r.ScheduledOrders.LastOrDefault()?.FinishTime ?? 0));
            }
        }
        return sb.ToString();
    }

    private static (double Avg, double Median, ScheduleResult Last) Measure(IScheduler scheduler, IReadOnlyList<Order> orders, int runs, int seed, StringBuilder raw)
    {
        for (int i = 0; i < 2; i++) scheduler.Schedule(orders);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var times = new double[runs];
        ScheduleResult last = null!;
        for (int i = 0; i < runs; i++)
        {
            var sw = Stopwatch.StartNew();
            last = scheduler.Schedule(orders);
            sw.Stop();
            times[i] = sw.Elapsed.TotalMilliseconds;
            raw.Append(string.Format(Inv, "{0},{1},{2},{3},OK,{4:G17},{5}\n", orders.Count, last.AlgorithmName, last.StrategyName, i + 1, times[i], seed));
        }
        Array.Sort(times);
        return (times.Average(), runs % 2 == 1 ? times[runs / 2] : (times[runs / 2 - 1] + times[runs / 2]) / 2, last);
    }

    private static void AppendScaling(StringBuilder sb, int n, ScheduleResult r, int runs, double avg, double median, Dictionary<string, double> previous)
    {
        string growth = previous.TryGetValue(r.AlgorithmName, out double prev) && prev > 0 ? (median / prev).ToString("G17", Inv) : "";
        previous[r.AlgorithmName] = median;
        sb.Append(string.Format(Inv, "{0},Dynamic_Random,{1},{2},{3},OK,{4:G17},{5:G17},{6},true,{7:G17},{8},{9}\n",
            n, r.AlgorithmName, r.StrategyName, runs, avg, median, growth, r.AverageWaitingTime, r.LateCount, r.MaxLateness));
    }

    private static string Command(string executable, params string[] arguments)
    {
        try
        {
            var info = new ProcessStartInfo(executable) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (string arg in arguments) info.ArgumentList.Add(arg);
            using var process = Process.Start(info)!;
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0 ? output.Trim() : "Unavailable";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { return "Unavailable"; }
    }

    private static string LinuxValue(string path, string key)
    {
        if (!File.Exists(path))
            return "Unavailable";

        return File.ReadLines(path)
            .FirstOrDefault(l => l.StartsWith(key, StringComparison.Ordinal))?
            .Split(':', 2)[1]
            .Trim() ?? "Unavailable";
    }
}
