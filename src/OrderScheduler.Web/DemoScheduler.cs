using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.IO;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Web;

public sealed record DemoRun(IReadOnlyList<Order> Orders, ScheduleResult Result)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<IReadOnlyList<Order>>? HeapSnapshots { get; init; }
}

public sealed class DemoScheduler
{
    public IReadOnlyList<Order> LoadOrders(string dataset)
    {
        string file = dataset switch
        {
            "dynamic" => "02_dynamic_5_orders.csv",
            "static" => "01_standard_4_orders.csv",
            _ => throw new ArgumentException("Bộ dữ liệu không hợp lệ.")
        };
        return CsvOrderLoader.LoadFromFile(Path.Combine(AppContext.BaseDirectory, "data", file));
    }

    public DemoRun Run(string dataset, string strategy, string method)
    {
        var orders = LoadOrders(dataset);
        var selected = strategy switch
        {
            "fifo" => SchedulingStrategy.Fifo,
            "priority" => SchedulingStrategy.HighestPriorityFirst,
            "spt" => SchedulingStrategy.ShortestProcessingTime,
            "edd" => SchedulingStrategy.EarliestDueDate,
            _ => throw new ArgumentException("Chiến lược không hợp lệ.")
        };
        IScheduler scheduler = method switch
        {
            "heap" => new HeapScheduler(selected),
            "linear" => new LinearScanScheduler(selected),
            _ => throw new ArgumentException("Cách cài đặt không hợp lệ.")
        };
        if (scheduler is HeapScheduler heap)
        {
            var snapshots = new List<IReadOnlyList<Order>>();
            var result = heap.ScheduleWithSnapshots(orders, snapshots.Add);
            return new DemoRun(orders, result) { HeapSnapshots = snapshots.AsReadOnly() };
        }
        return new DemoRun(orders, scheduler.Schedule(orders));
    }
}
