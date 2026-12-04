using System.Diagnostics;
using System.Globalization;
using System.Text;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.DataGen;
using OrderScheduler.Core.IO;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Core.Benchmark;

public sealed record BenchmarkSummary(string ScalingCsvPath, string ScenariosCsvPath, string QualityStaticCsvPath);

public static class BenchmarkRunner
{
    public const int DefaultSeed = 20261215;
    public static readonly int[] DefaultScalingSizes = { 100, 500, 1000, 2000, 5000, 10000, 25000, 50000, 100000 };
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static BenchmarkSummary RunAll(string outputDir, string dataDir, int[]? scalingSizes = null,
        int linearScanMaxN = 25000, int scenarioSize = 5000, int staticQualitySize = 1000, int repeats = 5, int seed = DefaultSeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDir);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDir);
        Directory.CreateDirectory(outputDir);

        WarmUpJit(seed);
        var s = new BenchmarkSummary(
            Path.Combine(outputDir, "benchmark_scaling.csv"),
            Path.Combine(outputDir, "benchmark_scenarios.csv"),
            Path.Combine(outputDir, "benchmark_quality_static.csv"));
        File.WriteAllText(s.ScalingCsvPath, RunScaling(scalingSizes ?? DefaultScalingSizes, linearScanMaxN, repeats, seed), Utf8NoBom);
        File.WriteAllText(s.ScenariosCsvPath, RunScenarios(scenarioSize, repeats, seed), Utf8NoBom);
        File.WriteAllText(s.QualityStaticCsvPath, RunQualityStatic(dataDir, staticQualitySize, seed), Utf8NoBom);
        return s;
    }

    private static void WarmUpJit(int seed)
    {
        List<Order> dyn = OrderDataGenerator.Generate(300, DatasetScenario.Random, seed, staticBatch: false);
        List<Order> stat = OrderDataGenerator.Generate(300, DatasetScenario.Random, seed, staticBatch: true);
        IScheduler[] scheds = { new HeapScheduler(SchedulingStrategy.HighestPriorityFirst), new LinearScanScheduler(SchedulingStrategy.HighestPriorityFirst), new FifoQueueScheduler(), new OneTimeSortScheduler(SchedulingStrategy.HighestPriorityFirst), new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst) };
        var moore = new MooreHodgsonScheduler();
        for (int round = 0; round < 3; round++)
        {
            for (int i = 0; i < 40; i++) { foreach (IScheduler sc in scheds) sc.Schedule(dyn); moore.Schedule(stat); }
            Thread.Sleep(120);
        }
    }

    private static string RunScaling(int[] sizes, int linearScanMaxN, int repeats, int seed)
    {
        var sb = new StringBuilder("N,InputType,Algorithm,Strategy,Runs,Status,AvgMs,MedianMs,GrowthVsPrev,MatchesHeap,AvgWaitingTime,LateCount,MaxLateness\n");
        var prevMed = new Dictionary<string, double>(StringComparer.Ordinal);
        bool linearExceeded = false;
        foreach (int n in sizes)
        {
            List<Order> dyn = OrderDataGenerator.Generate(n, DatasetScenario.Random, seed, staticBatch: false);
            List<Order> stat = OrderDataGenerator.Generate(n, DatasetScenario.Random, seed, staticBatch: true);
            var (hAvg, hMed, hRes) = Measure(new HeapScheduler(SchedulingStrategy.HighestPriorityFirst), dyn, 2, repeats);
            AppendScaling(sb, n, "Dynamic_Random", hRes, repeats, hAvg, hMed, prevMed, "true");

            if (n > linearScanMaxN || linearExceeded)
                sb.Append($"{n},Dynamic_Random,LinearScanScheduler,Priority,0,Skipped_O_n2,,,,N/A,,,\n");
            else
            {
                int lWarm = n >= 10000 ? 1 : 2, lRuns = n >= 10000 ? Math.Min(repeats, 3) : repeats;
                var (lAvg, lMed, lRes) = Measure(new LinearScanScheduler(SchedulingStrategy.HighestPriorityFirst), dyn, lWarm, lRuns);
                if (!SchedulesMatch(hRes, lRes)) throw new InvalidOperationException($"Heap và LinearScan lệch tại n={n}.");
                AppendScaling(sb, n, "Dynamic_Random", lRes, lRuns, lAvg, lMed, prevMed, "true");
                if (lAvg > 5000.0) linearExceeded = true;
            }
            var (fAvg, fMed, fRes) = Measure(new FifoQueueScheduler(), dyn, 2, repeats);
            AppendScaling(sb, n, "Dynamic_Random", fRes, repeats, fAvg, fMed, prevMed, "N/A");
            var (sAvg, sMed, sRes) = Measure(new OneTimeSortScheduler(SchedulingStrategy.HighestPriorityFirst), dyn, 2, repeats);
            AppendScaling(sb, n, "Dynamic_Random", sRes, repeats, sAvg, sMed, prevMed, SchedulesMatch(hRes, sRes) ? "true" : "false");
            var (mAvg, mMed, mRes) = Measure(new MooreHodgsonScheduler(), stat, 2, repeats);
            AppendScaling(sb, n, "Static_Random", mRes, repeats, mAvg, mMed, prevMed, "N/A");
        }
        return sb.ToString();
    }

    private static string RunScenarios(int n, int repeats, int seed)
    {
        var sb = new StringBuilder("Scenario,N,Algorithm,Strategy,Runs,AvgMs,MedianMs,MatchesHeap,AvgWaitingTime,LateCount,MaxLateness\n");
        int lWarm = n >= 10000 ? 1 : 2, lRuns = n >= 10000 ? Math.Min(repeats, 3) : repeats;
        foreach (DatasetScenario sc in Enum.GetValues<DatasetScenario>())
        {
            List<Order> orders = OrderDataGenerator.Generate(n, sc, seed, staticBatch: false);
            var (hAvg, hMed, hPrio) = Measure(new HeapScheduler(SchedulingStrategy.HighestPriorityFirst), orders, 2, repeats);
            AppendScenario(sb, sc, n, hPrio, repeats, hAvg, hMed, true);
            var (lAvg, lMed, lPrio) = Measure(new LinearScanScheduler(SchedulingStrategy.HighestPriorityFirst), orders, lWarm, lRuns);
            if (!SchedulesMatch(hPrio, lPrio)) throw new InvalidOperationException($"Heap và LinearScan lệch ở kịch bản {sc}.");
            AppendScenario(sb, sc, n, lPrio, lRuns, lAvg, lMed, true);
            var (sAvg, sMed, sPrio) = Measure(new OneTimeSortScheduler(SchedulingStrategy.HighestPriorityFirst), orders, 2, repeats);
            AppendScenario(sb, sc, n, sPrio, repeats, sAvg, sMed, SchedulesMatch(hPrio, sPrio));
            var (eAvg, eMed, eRes) = Measure(new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst), orders, 2, repeats);
            AppendScenario(sb, sc, n, eRes, repeats, eAvg, eMed, true);
            var (fAvg, fMed, fRes) = Measure(new FifoQueueScheduler(), orders, 2, repeats);
            if (!SchedulesMatch(new HeapScheduler(SchedulingStrategy.Fifo).Schedule(orders), fRes)) throw new InvalidOperationException($"FifoQueue lệch Heap ở {sc}.");
            AppendScenario(sb, sc, n, fRes, repeats, fAvg, fMed, true);
        }
        return sb.ToString();
    }

    private static string RunQualityStatic(string dataDir, int staticQualitySize, int seed)
    {
        var sb = new StringBuilder("Dataset,N,Strategy,Algorithm,AvgWaitingTime,MaxLateness,TotalLateness,LateCount,OnTimeRatePct,Makespan\n");
        var batches = new (string Name, List<Order> Orders)[] {
            ("01_standard_4_orders", CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "01_standard_4_orders.csv"))),
            ("02_warehouse_6_orders", CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "02_warehouse_6_orders.csv"))),
            ("09_edf_vs_moore_hodgson", CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "09_edf_vs_moore_hodgson.csv"))),
            ($"static_random_{staticQualitySize}", OrderDataGenerator.Generate(staticQualitySize, DatasetScenario.Random, seed, staticBatch: true))
        };
        IScheduler[] schedulers = { new FifoQueueScheduler(), new HeapScheduler(SchedulingStrategy.HighestPriorityFirst), new HeapScheduler(SchedulingStrategy.ShortestJobFirst), new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst), new MooreHodgsonScheduler() };
        foreach (var (name, orders) in batches)
            foreach (IScheduler s in schedulers)
            {
                ScheduleResult r = s.Schedule(orders);
                double onTime = r.TotalOrders == 0 ? 100.0 : (r.TotalOrders - r.LateCount) * 100.0 / r.TotalOrders;
                int makespan = r.ScheduledOrders.Count == 0 ? 0 : r.ScheduledOrders[^1].FinishTime;
                sb.Append(string.Format(Inv, "{0},{1},{2},{3},{4:F2},{5},{6},{7},{8:F2},{9}\n", name, r.TotalOrders, r.StrategyName, r.AlgorithmName, r.AverageWaitingTime, r.MaxLateness, r.TotalLateness, r.LateCount, onTime, makespan));
            }
        return sb.ToString();
    }

    private static (double AvgMs, double MedianMs, ScheduleResult Last) Measure(IScheduler scheduler, IReadOnlyList<Order> orders, int warmup, int runs)
    {
        ScheduleResult last = null!;
        for (int i = 0; i < warmup; i++) last = scheduler.Schedule(orders);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var times = new double[runs];
        for (int i = 0; i < runs; i++) { var sw = Stopwatch.StartNew(); last = scheduler.Schedule(orders); sw.Stop(); times[i] = sw.Elapsed.TotalMilliseconds; }
        Array.Sort(times);
        return (times.Average(), runs % 2 == 1 ? times[runs / 2] : (times[runs / 2 - 1] + times[runs / 2]) / 2.0, last);
    }

    private static void AppendScaling(StringBuilder sb, int n, string input, ScheduleResult r, int runs, double avg, double med, Dictionary<string, double> prevMed, string matchesHeap)
    {
        string growth = prevMed.TryGetValue(r.AlgorithmName, out double prev) && prev > 0 ? (med / prev).ToString("F2", Inv) : "";
        prevMed[r.AlgorithmName] = med;
        sb.Append(string.Format(Inv, "{0},{1},{2},{3},{4},OK,{5:F4},{6:F4},{7},{8},{9:F2},{10},{11}\n", n, input, r.AlgorithmName, r.StrategyName, runs, avg, med, growth, matchesHeap, r.AverageWaitingTime, r.LateCount, r.MaxLateness));
    }

    private static void AppendScenario(StringBuilder sb, DatasetScenario sc, int n, ScheduleResult r, int runs, double avg, double med, bool matches)
        => sb.Append(string.Format(Inv, "{0},{1},{2},{3},{4},{5:F4},{6:F4},{7},{8:F2},{9},{10}\n", sc, n, r.AlgorithmName, r.StrategyName, runs, avg, med, matches ? "true" : "false", r.AverageWaitingTime, r.LateCount, r.MaxLateness));

    private static bool SchedulesMatch(ScheduleResult a, ScheduleResult b)
    {
        if (a.TotalOrders != b.TotalOrders || a.LateCount != b.LateCount || a.MaxLateness != b.MaxLateness || Math.Abs(a.AverageWaitingTime - b.AverageWaitingTime) > 1e-9 || a.ScheduledOrders.Count != b.ScheduledOrders.Count) return false;
        for (int i = 0; i < a.ScheduledOrders.Count; i++)
            if (a.ScheduledOrders[i].Order.OrderId != b.ScheduledOrders[i].Order.OrderId || a.ScheduledOrders[i].StartTime != b.ScheduledOrders[i].StartTime || a.ScheduledOrders[i].FinishTime != b.ScheduledOrders[i].FinishTime) return false;
        return true;
    }
}
