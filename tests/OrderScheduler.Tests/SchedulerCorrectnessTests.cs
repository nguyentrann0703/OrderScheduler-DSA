using System;
using System.Collections.Generic;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.DataGen;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Tests;

public sealed class SchedulerCorrectnessTests
{
    private static readonly SchedulingStrategy[] AllStrategies =
    {
        SchedulingStrategy.Fifo,
        SchedulingStrategy.HighestPriorityFirst,
        SchedulingStrategy.ShortestJobFirst,
        SchedulingStrategy.EarliestDeadlineFirst
    };

    private static List<Order> CreateStandard4Orders()
    {
        return new List<Order>
        {
            new("A", 3, 0, 6, 8, "Đơn A", "Shopee"),
            new("B", 5, 0, 2, 4, "Đơn B", "Shopee Express"),
            new("C", 1, 0, 8, 20, "Đơn C", "Standard"),
            new("D", 4, 0, 3, 9, "Đơn D", "Lazada Instant")
        };
    }

    [Fact]
    public void Standard4Orders_MatchesHandCalculatedMetricsForFifoSjfAndEdf()
    {
        List<Order> orders = CreateStandard4Orders();

        // FIFO: A -> B -> C -> D | avgWait = 7.5, late = 2, maxLate = 10
        foreach (IScheduler fifoScheduler in new IScheduler[]
        {
            new FifoQueueScheduler(),
            new HeapScheduler(SchedulingStrategy.Fifo),
            new LinearScanScheduler(SchedulingStrategy.Fifo),
            new OneTimeSortScheduler(SchedulingStrategy.Fifo)
        })
        {
            ScheduleResult fifo = fifoScheduler.Schedule(orders);
            Assert.Equal(new[] { "A", "B", "C", "D" }, ExtractOrderIds(fifo));
            Assert.Equal(7.5, fifo.AverageWaitingTime, 6);
            Assert.Equal(2, fifo.LateCount);
            Assert.Equal(10, fifo.MaxLateness);
            Assert.Equal(19, fifo.ScheduledOrders[^1].FinishTime);
        }

        // SJF: B -> D -> A -> C | avgWait = 4.5, late = 1, maxLate = 3
        foreach (IScheduler sjfScheduler in new IScheduler[]
        {
            new HeapScheduler(SchedulingStrategy.ShortestJobFirst),
            new LinearScanScheduler(SchedulingStrategy.ShortestJobFirst),
            new OneTimeSortScheduler(SchedulingStrategy.ShortestJobFirst)
        })
        {
            ScheduleResult sjf = sjfScheduler.Schedule(orders);
            Assert.Equal(new[] { "B", "D", "A", "C" }, ExtractOrderIds(sjf));
            Assert.Equal(4.5, sjf.AverageWaitingTime, 6);
            Assert.Equal(1, sjf.LateCount);
            Assert.Equal(3, sjf.MaxLateness);
            Assert.Equal(19, sjf.ScheduledOrders[^1].FinishTime);
        }

        // EDF: B -> A -> D -> C | avgWait = 5.25, late = 1, maxLate = 2
        foreach (IScheduler edfScheduler in new IScheduler[]
        {
            new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst),
            new LinearScanScheduler(SchedulingStrategy.EarliestDeadlineFirst),
            new OneTimeSortScheduler(SchedulingStrategy.EarliestDeadlineFirst)
        })
        {
            ScheduleResult edf = edfScheduler.Schedule(orders);
            Assert.Equal(new[] { "B", "A", "D", "C" }, ExtractOrderIds(edf));
            Assert.Equal(5.25, edf.AverageWaitingTime, 6);
            Assert.Equal(1, edf.LateCount);
            Assert.Equal(2, edf.MaxLateness);
            Assert.Equal(19, edf.ScheduledOrders[^1].FinishTime);
        }
    }

    [Fact]
    public void HeapAndLinearScan_Match100PercentAcross100RandomDatasetsAndAllStrategies()
    {
        for (int i = 0; i < 100; i++)
        {
            bool staticBatch = i < 50;
            DatasetScenario scenario = (i % 5) switch
            {
                0 => DatasetScenario.Random,
                1 => DatasetScenario.SamePriority,
                2 => DatasetScenario.PreSorted,
                3 => DatasetScenario.ReverseSorted,
                _ => DatasetScenario.FlashSalePeak
            };

            int count = 5 + (i % 25);
            List<Order> orders = OrderDataGenerator.Generate(count, scenario, seed: 1000 + i, staticBatch);

            foreach (SchedulingStrategy strategy in AllStrategies)
            {
                ScheduleResult heapResult = new HeapScheduler(strategy).Schedule(orders);
                ScheduleResult linearResult = new LinearScanScheduler(strategy).Schedule(orders);

                AssertSchedulesEqual(heapResult, linearResult);

                if (strategy == SchedulingStrategy.Fifo)
                {
                    ScheduleResult queueResult = new FifoQueueScheduler().Schedule(orders);
                    AssertSchedulesEqual(heapResult, queueResult);
                }

                if (staticBatch)
                {
                    ScheduleResult sortResult = new OneTimeSortScheduler(strategy).Schedule(orders);
                    AssertSchedulesEqual(heapResult, sortResult);
                }
            }
        }
    }

    [Fact]
    public void OneTimeSortScheduler_OnDynamicArrivals_CanDifferFromHeapAndSitIdle()
    {
        var dynamicOrders = new List<Order>
        {
            new("D1", 1, 0, 5, 12),
            new("D2", 5, 2, 3, 10)
        };

        ScheduleResult heapPriority = new HeapScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(dynamicOrders);
        ScheduleResult sortPriority = new OneTimeSortScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(dynamicOrders);

        Assert.Equal(new[] { "D1", "D2" }, ExtractOrderIds(heapPriority));
        Assert.Equal(new[] { "D2", "D1" }, ExtractOrderIds(sortPriority));
        Assert.Equal(0, heapPriority.ScheduledOrders[0].StartTime);
        Assert.Equal(2, sortPriority.ScheduledOrders[0].StartTime);
    }

    [Fact]
    public void BruteForceVerification_On30RandomStaticBatches_ConfirmsOptimalityOfSjfAndEdf()
    {
        var sjfScheduler = new HeapScheduler(SchedulingStrategy.ShortestJobFirst);
        var edfScheduler = new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst);

        for (int i = 0; i < 30; i++)
        {
            int n = i < 15 ? 6 : 7;
            var rng = new Random(5000 + i);
            var orders = new List<Order>(n);

            // Sinh các lô đơn đầu ca với hạn chót vừa phải để có cả đúng hạn lẫn trễ hạn
            for (int j = 0; j < n; j++)
            {
                int priority = rng.Next(1, 6);
                int proc = rng.Next(2, 10);
                int deadline = proc + rng.Next(1, n * 4);
                orders.Add(new Order($"BF{j + 1}", priority, 0, proc, deadline));
            }

            BruteForceOptimalResult optimal = BruteForceVerifier.FindOptimal(orders);
            ScheduleResult sjf = sjfScheduler.Schedule(orders);
            ScheduleResult edf = edfScheduler.Schedule(orders);

            Assert.Equal(optimal.OptimalAverageWaitingTime, sjf.AverageWaitingTime, 9);
            Assert.Equal(optimal.OptimalMaxLateness, edf.MaxLateness);
        }
    }

    [Fact]
    public void BruteForceVerifier_ValidatesMaxOrderCountAndStaticBatchPrecondition()
    {
        var nineOrders = OrderDataGenerator.Generate(9, DatasetScenario.Random, seed: 77, staticBatch: true);
        Assert.Throws<ArgumentOutOfRangeException>(() => BruteForceVerifier.FindOptimal(nineOrders));

        var dynamicOrders = new List<Order> { new("D1", 3, 1, 4, 10) };
        Assert.Throws<ArgumentException>(() => BruteForceVerifier.FindOptimal(dynamicOrders));
    }

    internal static void AssertSchedulesEqual(ScheduleResult expected, ScheduleResult actual)
    {
        Assert.Equal(expected.TotalOrders, actual.TotalOrders);
        Assert.Equal(expected.AverageWaitingTime, actual.AverageWaitingTime, 9);
        Assert.Equal(expected.TotalLateness, actual.TotalLateness);
        Assert.Equal(expected.MaxLateness, actual.MaxLateness);
        Assert.Equal(expected.LateCount, actual.LateCount);

        for (int i = 0; i < expected.ScheduledOrders.Count; i++)
        {
            ScheduledOrder e = expected.ScheduledOrders[i];
            ScheduledOrder a = actual.ScheduledOrders[i];

            Assert.Equal(e.Sequence, a.Sequence);
            Assert.Equal(e.Order.OrderId, a.Order.OrderId);
            Assert.Equal(e.StartTime, a.StartTime);
            Assert.Equal(e.FinishTime, a.FinishTime);
            Assert.Equal(e.WaitingTime, a.WaitingTime);
            Assert.Equal(e.Lateness, a.Lateness);
            Assert.Equal(e.IsLate, a.IsLate);
        }
    }

    private static string[] ExtractOrderIds(ScheduleResult result)
    {
        var ids = new string[result.ScheduledOrders.Count];
        for (int i = 0; i < result.ScheduledOrders.Count; i++)
        {
            ids[i] = result.ScheduledOrders[i].Order.OrderId;
        }
        return ids;
    }
}
