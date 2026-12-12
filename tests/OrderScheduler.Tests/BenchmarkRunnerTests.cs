using System;
using System.IO;
using OrderScheduler.Core.Benchmark;

namespace OrderScheduler.Tests;

public sealed class BenchmarkRunnerTests
{
    private static string GetDataDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            string candidate = Path.Combine(current.FullName, "data");
            if (Directory.Exists(candidate)) return candidate;
            current = current.Parent;
        }
        throw new DirectoryNotFoundException("Không tìm thấy thư mục data/.");
    }

    [Fact]
    public void RunAll_SmallSizes_CreatesAllThreeValidCsvFilesWithoutBom()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"ordersched_bench_{Guid.NewGuid():N}");
        try
        {
            BenchmarkSummary summary = BenchmarkRunner.RunAll(
                tempDir,
                GetDataDirectory(),
                scalingSizes: new[] { 20, 50, 100 },
                linearScanMaxN: 50,
                scenarioSize: 60,
                staticQualitySize: 50,
                repeats: 2);

            string[] scaling = ReadAndValidateCsv(summary.ScalingCsvPath,
                "N,InputType,Algorithm,Strategy,Runs,Status,AvgMs,MedianMs,GrowthVsPrev,MatchesHeap,AvgWaitingTime,LateCount,MaxLateness", 7, 13);
            string[] scenarios = ReadAndValidateCsv(summary.ScenariosCsvPath,
                "Scenario,N,Algorithm,Strategy,Runs,AvgMs,MedianMs,MatchesHeap,AvgWaitingTime,LateCount,MaxLateness", 21, 11);
            string[] quality = ReadAndValidateCsv(summary.QualityStaticCsvPath,
                "Dataset,N,Strategy,Algorithm,AvgWaitingTime,MaxLateness,TotalLateness,LateCount,OnTimeRatePct,Makespan", 13, 10);

            Assert.Contains(scaling, line => line.StartsWith("100,Dynamic_Random,LinearScanScheduler,Priority,0,Skipped_O_n2,", StringComparison.Ordinal));
            Assert.Contains(scaling, line => line.StartsWith("50,Dynamic_Random,LinearScanScheduler,Priority,2,OK,", StringComparison.Ordinal) && line.Contains(",true,", StringComparison.Ordinal));

            foreach (string scenario in new[] { "Random", "SamePriority", "PreSorted", "ReverseSorted", "FlashSalePeak" })
            {
                foreach (string pair in new[] { "HeapScheduler,Priority", "LinearScanScheduler,Priority", "HeapScheduler,EDF", "HeapScheduler,FIFO" })
                {
                    Assert.Contains(scenarios, line => line.StartsWith($"{scenario},60,{pair},", StringComparison.Ordinal)
                        && line.Split(',')[7] == "true");
                }
            }

            foreach (string batch in new[] { "01_standard_4_orders,4", "02_warehouse_6_orders,6", "static_random_50,50" })
            {
                foreach (string strategy in new[] { "FIFO", "Priority", "SJF", "EDF" })
                {
                    Assert.Contains(quality, line => line.StartsWith($"{batch},{strategy},HeapScheduler,", StringComparison.Ordinal));
                }
            }
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void RunAll_InvalidPaths_ThrowsArgumentException()
    {
        string validData = GetDataDirectory();
        Assert.Throws<ArgumentException>(() => BenchmarkRunner.RunAll("   ", validData));
        Assert.Throws<ArgumentException>(() => BenchmarkRunner.RunAll(Path.GetTempPath(), ""));
    }

    private static string[] ReadAndValidateCsv(string path, string expectedHeader, int expectedLines, int expectedColumns)
    {
        Assert.True(File.Exists(path), $"Thiếu file CSV: {path}");
        byte[] bytes = File.ReadAllBytes(path);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "CSV không được chứa UTF-8 BOM.");

        string[] lines = File.ReadAllLines(path);
        Assert.Equal(expectedLines, lines.Length);
        Assert.Equal(expectedHeader, lines[0]);

        foreach (string line in lines)
        {
            Assert.False(string.IsNullOrWhiteSpace(line));
            Assert.Equal(expectedColumns, line.Split(',').Length);
        }
        return lines;
    }
}
