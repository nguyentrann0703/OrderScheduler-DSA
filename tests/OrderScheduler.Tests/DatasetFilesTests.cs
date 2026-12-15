using System.Text.Json;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.IO;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Tests;

public sealed class DatasetFilesTests
{
    internal static string GetDataDirectory()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            // Web references also copy data/ to the test output. CLI smoke tests need
            // the repository directory, not that copied runtime data directory.
            if (File.Exists(Path.Combine(dir.FullName, "OrderScheduler.sln")) && Directory.Exists(Path.Combine(dir.FullName, "data")))
                return Path.Combine(dir.FullName, "data");
        throw new DirectoryNotFoundException("Không tìm thấy data/.");
    }

    [Fact]
    public void ApprovedFiles_ExactlyTwoWithSevenColumnsAndExactOrderedInputs()
    {
        string dir = GetDataDirectory();
        Assert.Equal(new[] { "01_standard_4_orders.csv", "02_dynamic_5_orders.csv" },
            Directory.GetFiles(dir, "*.csv").Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal));
        using var expected = ApprovedCasesTests.ReadExpected();
        foreach (var ds in expected.RootElement.GetProperty("datasets").EnumerateObject())
        {
            var path = Path.Combine(dir, Path.GetFileName(ds.Value.GetProperty("suggestedPath").GetString()!));
            Assert.All(File.ReadAllLines(path), line => Assert.Equal(7, line.Split(',').Length));
            Assert.Equal(ApprovedCasesTests.ReadOrders(ds.Value).Select(ApprovedCasesTests.OrderValues),
                CsvOrderLoader.LoadFromFile(path).Select(ApprovedCasesTests.OrderValues));
        }
    }

    [Fact]
    public void LegacyFixedInputs_PreserveParityAndDomainPropertiesWithoutExtraCsvFiles()
    {
        var fixtures = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "LegacyDatasets.json")))!;
        foreach (var (name, csv) in fixtures)
        {
            var orders = CsvOrderLoader.LoadFromText(csv);
            foreach (var strategy in Enum.GetValues<SchedulingStrategy>())
                SchedulerCorrectnessTests.AssertSchedulesEqual(new HeapScheduler(strategy).Schedule(orders), new LinearScanScheduler(strategy).Schedule(orders));
            var priority = new HeapScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(orders);
            if (name.StartsWith("02_")) Assert.Equal(5, new HeapScheduler(SchedulingStrategy.Fifo).Schedule(orders).LateCount);
            if (name.StartsWith("03_")) Assert.Empty(orders);
            if (name.StartsWith("04_")) Assert.Single(orders);
            if (name.StartsWith("05_")) SchedulerCorrectnessTests.AssertSchedulesEqual(new HeapScheduler(SchedulingStrategy.Fifo).Schedule(orders), priority);
            if (name.StartsWith("07_") || name.StartsWith("11_"))
            {
                int prev = 0, jumps = 0;
                foreach (var row in priority.ScheduledOrders) { if (row.StartTime > prev) jumps++; prev = row.FinishTime; }
                Assert.True(jumps >= (name.StartsWith("07_") ? 2 : 1));
            }
            if (name.StartsWith("08_")) Assert.Equal(orders.Count, new HeapScheduler(SchedulingStrategy.EarliestDueDate).Schedule(orders).LateCount);
            if (name.StartsWith("11_")) Assert.Equal(20, orders.Count);
        }
    }
}
