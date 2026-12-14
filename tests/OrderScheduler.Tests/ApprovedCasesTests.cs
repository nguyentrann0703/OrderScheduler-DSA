using System.Text.Json;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.IO;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Tests;

// Fixed proposal answers are independent of both implementations.
public sealed class ApprovedCasesTests
{
    internal static JsonDocument ReadExpected() => JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ApprovedExpected.json")));
    internal static List<Order> ReadOrders(JsonElement fixture) => fixture.GetProperty("orders").EnumerateArray()
        .Select(o => new Order(o.GetProperty("orderId").GetString()!, o.GetProperty("priority").GetInt32(), o.GetProperty("arrivalTime").GetInt32(),
            o.GetProperty("processingTime").GetInt32(), o.GetProperty("deadline").GetInt32(), o.GetProperty("description").GetString(), o.GetProperty("channel").GetString())).ToList();
    internal static string OrderValues(Order o) => $"{o.OrderId}|{o.Priority}|{o.ArrivalTime}|{o.ProcessingTime}|{o.Deadline}|{o.Description}|{o.Channel}";
    private static SchedulingStrategy Strategy(string name) => name switch { "FIFO" => SchedulingStrategy.Fifo, "Priority" => SchedulingStrategy.HighestPriorityFirst, "SJF" => SchedulingStrategy.ShortestJobFirst, "EDF" => SchedulingStrategy.EarliestDeadlineFirst, _ => throw new ArgumentException(name) };

    [Fact]
    public void ApprovedSchedules_AllRowsAndMetricsMatchIndependentAnswers_ExportsRealActualWhenRequested()
    {
        using var doc = ReadExpected();
        var actuals = new Dictionary<string, object>();
        foreach (var ds in doc.RootElement.GetProperty("datasets").EnumerateObject())
        {
            var orders = CsvOrderLoader.LoadFromFile(Path.Combine(DatasetFilesTests.GetDataDirectory(), Path.GetFileName(ds.Value.GetProperty("suggestedPath").GetString()!)));
            foreach (var expected in ds.Value.GetProperty("expectedByStrategy").EnumerateObject())
                RunCase(ds.Name + "/" + expected.Name, orders, expected.Value, actuals);
        }
        foreach (string group in new[] { "cases", "deep" })
            foreach (var fixture in doc.RootElement.GetProperty(group).EnumerateObject())
                foreach (var expected in fixture.Value.EnumerateObject().Where(p => p.Name is "Priority" or "SJF" or "EDF" or "FIFO"))
                    RunCase(fixture.Name + "/" + expected.Name, ReadOrders(fixture.Value), expected.Value, actuals);
        string? output = Environment.GetEnvironmentVariable("ORDERSCHEDULER_ACTUAL_PATH");
        if (!string.IsNullOrWhiteSpace(output))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
            File.WriteAllText(output, JsonSerializer.Serialize(new { producer = "C# xUnit ApprovedCasesTests", cases = actuals }, new JsonSerializerOptions { WriteIndented = true }));
        }
    }

    private static void RunCase(string id, IReadOnlyList<Order> orders, JsonElement expected, Dictionary<string, object> actuals)
    {
        var strategy = Strategy(expected.GetProperty("strategy").GetString()!);
        foreach (IScheduler scheduler in new IScheduler[] { new HeapScheduler(strategy), new LinearScanScheduler(strategy) })
        {
            var r = scheduler.Schedule(orders);
            Assert.Equal(expected.GetProperty("averageWaitingTime").GetDouble(), r.AverageWaitingTime, 9);
            Assert.Equal(expected.GetProperty("maxLateness").GetInt32(), r.MaxLateness);
            Assert.Equal(expected.GetProperty("totalLateness").GetInt64(), r.TotalLateness);
            Assert.Equal(expected.GetProperty("lateCount").GetInt32(), r.LateCount);
            Assert.Equal(expected.GetProperty("makespan").GetInt32(), r.ScheduledOrders.LastOrDefault()?.FinishTime ?? 0);
            var rows = expected.GetProperty("rows").EnumerateArray().ToArray();
            Assert.Equal(rows.Length, r.TotalOrders);
            for (int i = 0; i < rows.Length; i++)
            {
                var e = rows[i]; var a = r.ScheduledOrders[i];
                Assert.Equal(e.GetProperty("orderId").GetString(), a.Order.OrderId);
                Assert.Equal(e.GetProperty("sequence").GetInt32(), a.Sequence);
                Assert.Equal(e.GetProperty("startTime").GetInt32(), a.StartTime);
                Assert.Equal(e.GetProperty("finishTime").GetInt32(), a.FinishTime);
                Assert.Equal(e.GetProperty("waitingTime").GetInt32(), a.WaitingTime);
                Assert.Equal(e.GetProperty("lateness").GetInt32(), a.Lateness);
                Assert.Equal(e.GetProperty("isLate").GetBoolean(), a.IsLate);
            }
            AssertInvariants(orders, r);
            actuals[id + "/" + r.AlgorithmName] = r;
            string? reportId = id switch
            {
                "static_4_orders/Priority" => "KT01", "static_4_orders/FIFO" => "KT02",
                "static_4_orders/SJF" => "KT03", "static_4_orders/EDF" => "KT04",
                "dynamic_5_orders/Priority" => "KT05", _ => null
            };
            if (reportId is not null) actuals[reportId + "/" + r.AlgorithmName] = r;
        }
    }

    internal static void AssertInvariants(IReadOnlyList<Order> orders, ScheduleResult r)
    {
        Assert.Equal(orders.Count, r.TotalOrders);
        Assert.Equal(orders.Select(o => o.OrderId).OrderBy(x => x, StringComparer.Ordinal), r.ScheduledOrders.Select(o => o.Order.OrderId).OrderBy(x => x, StringComparer.Ordinal));
        int finish = 0;
        foreach (var row in r.ScheduledOrders)
        {
            Assert.True(row.StartTime >= finish && row.StartTime >= row.Order.ArrivalTime);
            Assert.Equal(row.Order.ProcessingTime, row.FinishTime - row.StartTime);
            finish = row.FinishTime;
        }
    }
}
