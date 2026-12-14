using System.Globalization;
using System.Text.Json;
using OrderScheduler.Core.Benchmark;

namespace OrderScheduler.Tests;

public sealed class BenchmarkRunnerTests
{
    [Fact]
    public void RunAll_EmitsEightQualityRowsScalingSkipAndAuditableRawMedians()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"ordersched bench {Guid.NewGuid():N}");
        try
        {
            BenchmarkRunner.RunAll(dir, DatasetFilesTests.GetDataDirectory(), scalingSizes: new[] { 20, 50, 100 }, linearScanMaxN: 50, repeats: 2);
            var scaling = ReadCsv(Path.Combine(dir, "benchmark_scaling.csv"), 13);
            var quality = ReadCsv(Path.Combine(dir, "benchmark_quality.csv"), 10);
            var raw = ReadCsv(Path.Combine(dir, "benchmark_raw.csv"), 7);
            Assert.Equal(6, scaling.Length);
            Assert.Equal(8, quality.Length);
            Assert.Equal(new[] { "FIFO", "Priority", "SPT", "EDD", "FIFO", "Priority", "SPT", "EDD" }, quality.Select(r => r[2]));
            Assert.Equal(11, raw.Length); // ten measured runs, one skipped row
            Assert.Contains(scaling, r => r[0] == "100" && r[2] == "LinearScanScheduler" && r[5].StartsWith("Skipped"));
            Assert.Contains(raw, r => r[0] == "100" && r[1] == "LinearScanScheduler" && r[4].StartsWith("Skipped") && r[5] == "");
            foreach (var row in scaling.Where(r => r[5] == "OK"))
            {
                var times = raw.Where(r => r[0] == row[0] && r[1] == row[2] && r[4] == "OK")
                    .Select(r => double.Parse(r[5], CultureInfo.InvariantCulture)).OrderBy(x => x).ToArray();
                Assert.Equal(int.Parse(row[4]), times.Length);
                double median = times.Length % 2 == 1 ? times[times.Length / 2] : (times[times.Length / 2 - 1] + times[times.Length / 2]) / 2;
                Assert.Equal(median, double.Parse(row[7], CultureInfo.InvariantCulture), 9);
                Assert.Equal("true", row[9]);
            }
            using var metadata = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "benchmark_metadata.json")));
            Assert.Equal("Elapsed wall time of Schedule only", metadata.RootElement.GetProperty("measurement").GetString());
            Assert.True(metadata.RootElement.GetProperty("seed").GetInt32() > 0);
            Assert.False(File.Exists(Path.Combine(dir, "benchmark_scenarios.csv")));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void RunAll_InvalidArgumentsRejectBeforeMeasurement()
    {
        Assert.Throws<ArgumentException>(() => BenchmarkRunner.RunAll(" ", DatasetFilesTests.GetDataDirectory()));
        Assert.Throws<ArgumentException>(() => BenchmarkRunner.RunAll(Path.GetTempPath(), ""));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenchmarkRunner.RunAll(Path.GetTempPath(), DatasetFilesTests.GetDataDirectory(), repeats: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenchmarkRunner.RunAll(Path.GetTempPath(), DatasetFilesTests.GetDataDirectory(), scalingSizes: new[] { 0 }));
    }

    private static string[][] ReadCsv(string path, int columns)
    {
        var bytes = File.ReadAllBytes(path);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf);
        var rows = File.ReadAllLines(path).Select(l => l.Split(',')).ToArray();
        Assert.All(rows, r => Assert.Equal(columns, r.Length));
        return rows.Skip(1).ToArray();
    }
}
