using System;
using System.Collections.Generic;
using System.IO;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.IO;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Tests;

public sealed class DatasetFilesTests
{
    private static readonly string[] RequiredDatasets =
    {
        "01_standard_4_orders.csv",
        "02_warehouse_6_orders.csv",
        "03_empty.csv",
        "04_single_order.csv",
        "05_same_priority.csv",
        "06_same_arrival_burst.csv",
        "07_idle_gap_clock_jump.csv",
        "08_all_late_overload.csv",
        "09_edf_vs_moore_hodgson.csv",
        "10_tie_breaker_check.csv",
        "11_flash_sale_20_orders.csv",
        "12_large_1000_orders.csv"
    };

    private static string GetDataDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            string candidate = Path.Combine(current.FullName, "data");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Không tìm thấy thư mục data/ từ thư mục chạy test.");
    }

    [Fact]
    public void All12RequiredDatasetFilesExistAndPassConsistencyChecks()
    {
        string dataDir = GetDataDirectory();
        string[] allCsvFiles = Directory.GetFiles(dataDir, "*.csv");
        Assert.True(allCsvFiles.Length >= 12);

        foreach (string requiredName in RequiredDatasets)
        {
            string fullPath = Path.Combine(dataDir, requiredName);
            Assert.True(File.Exists(fullPath), $"Thiếu file dataset bắt buộc: {requiredName}");
        }

        var fifoQueue = new FifoQueueScheduler();
        var moore = new MooreHodgsonScheduler();

        foreach (string csvPath in allCsvFiles)
        {
            List<Order> orders = CsvOrderLoader.LoadFromFile(csvPath);

            ScheduleResult queueFifo = fifoQueue.Schedule(orders);
            foreach (SchedulingStrategy strategy in new[]
            {
                SchedulingStrategy.Fifo,
                SchedulingStrategy.HighestPriorityFirst,
                SchedulingStrategy.ShortestJobFirst,
                SchedulingStrategy.EarliestDeadlineFirst
            })
            {
                ScheduleResult heap = new HeapScheduler(strategy).Schedule(orders);
                ScheduleResult linear = new LinearScanScheduler(strategy).Schedule(orders);
                SchedulerCorrectnessTests.AssertSchedulesEqual(heap, linear);

                if (strategy == SchedulingStrategy.Fifo)
                {
                    SchedulerCorrectnessTests.AssertSchedulesEqual(heap, queueFifo);
                }
            }

            bool isStaticBatch = true;
            foreach (Order order in orders)
            {
                if (order.ArrivalTime > 0)
                {
                    isStaticBatch = false;
                    break;
                }
            }

            if (isStaticBatch)
            {
                ScheduleResult edf = new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst).Schedule(orders);
                ScheduleResult mooreResult = moore.Schedule(orders);
                Assert.True(mooreResult.LateCount <= edf.LateCount);
            }
        }
    }

    [Fact]
    public void SpecificDatasets_VerifyExpectedDomainProperties()
    {
        string dataDir = GetDataDirectory();

        // 01: 4 đơn tính tay
        List<Order> ds01 = CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "01_standard_4_orders.csv"));
        Assert.Equal(4, ds01.Count);
        Assert.Equal(7.5, new FifoQueueScheduler().Schedule(ds01).AverageWaitingTime, 6);
        Assert.Equal(4.5, new HeapScheduler(SchedulingStrategy.ShortestJobFirst).Schedule(ds01).AverageWaitingTime, 6);
        Assert.Equal(5.25, new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst).Schedule(ds01).AverageWaitingTime, 6);

        // 02: 6 đơn mẫu kho TMĐT
        List<Order> ds02 = CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "02_warehouse_6_orders.csv"));
        Assert.Equal(6, ds02.Count);
        Assert.Equal(5, new FifoQueueScheduler().Schedule(ds02).LateCount);
        Assert.Equal(2, new MooreHodgsonScheduler().Schedule(ds02).LateCount);

        // 03 & 04: rỗng & 1 đơn
        Assert.Empty(CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "03_empty.csv")));
        Assert.Single(CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "04_single_order.csv")));

        // 05: cùng Priority -> Priority giống hệt FIFO
        List<Order> ds05 = CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "05_same_priority.csv"));
        ScheduleResult ds05Fifo = new HeapScheduler(SchedulingStrategy.Fifo).Schedule(ds05);
        ScheduleResult ds05Prio = new HeapScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(ds05);
        SchedulerCorrectnessTests.AssertSchedulesEqual(ds05Fifo, ds05Prio);

        // 07: nhảy đồng hồ ít nhất 2 lần
        List<Order> ds07 = CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "07_idle_gap_clock_jump.csv"));
        ScheduleResult ds07Heap = new HeapScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(ds07);
        (int ds07Jumps, int ds07Idle) = MeasureClockJumps(ds07Heap);
        Assert.True(ds07Jumps >= 2);
        Assert.True(ds07Idle > 0);

        // 08: tất cả đều trễ
        List<Order> ds08 = CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "08_all_late_overload.csv"));
        Assert.Equal(ds08.Count, new MooreHodgsonScheduler().Schedule(ds08).LateCount);

        // 09: phản ví dụ Moore-Hodgson thắng EDF
        List<Order> ds09 = CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "09_edf_vs_moore_hodgson.csv"));
        ScheduleResult ds09Edf = new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst).Schedule(ds09);
        ScheduleResult ds09Moore = new MooreHodgsonScheduler().Schedule(ds09);
        Assert.True(ds09Moore.LateCount < ds09Edf.LateCount);

        // 11 & 12: Flash Sale 20 đơn và bộ lớn 1.000 đơn
        List<Order> ds11 = CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "11_flash_sale_20_orders.csv"));
        Assert.Equal(20, ds11.Count);
        (int ds11Jumps, _) = MeasureClockJumps(new HeapScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(ds11));
        Assert.True(ds11Jumps >= 1);

        List<Order> ds12 = CsvOrderLoader.LoadFromFile(Path.Combine(dataDir, "12_large_1000_orders.csv"));
        Assert.Equal(1000, ds12.Count);
    }

    private static (int JumpCount, int TotalIdleTime) MeasureClockJumps(ScheduleResult result)
    {
        int jumps = 0, idle = 0, previousFinish = 0;
        foreach (ScheduledOrder row in result.ScheduledOrders)
        {
            if (row.StartTime > previousFinish)
            {
                jumps++;
                idle += row.StartTime - previousFinish;
            }
            previousFinish = row.FinishTime;
        }
        return (jumps, idle);
    }
}
