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
        SchedulingStrategy.ShortestProcessingTime,
        SchedulingStrategy.EarliestDueDate
    };

    private static List<Order> CreateStandard4Orders()
    {
        return new List<Order>
        {
            new("A", 3, 0, 6, 8, "Đơn A", "Shopee"),
            new("B", 1, 0, 2, 4, "Đơn B", "Shopee Express"),
            new("C", 5, 0, 8, 20, "Đơn C", "Standard"),
            new("D", 2, 0, 3, 9, "Đơn D", "Lazada Instant")
        };
    }

    [Fact]
    public void LegacyStandard4Orders_MatchesHandCalculatedMetricsForFifoSptAndEdd()
    {
        List<Order> orders = CreateStandard4Orders();

        // FIFO: A -> B -> C -> D | avgWait = 7.5, late = 2, maxLate = 10
        foreach (IScheduler fifoScheduler in new IScheduler[]
        {
            new HeapScheduler(SchedulingStrategy.Fifo),
            new LinearScanScheduler(SchedulingStrategy.Fifo)
        })
        {
            ScheduleResult fifo = fifoScheduler.Schedule(orders);
            Assert.Equal(new[] { "A", "B", "C", "D" }, ExtractOrderIds(fifo));
            Assert.Equal(7.5, fifo.AverageWaitingTime, 6);
            Assert.Equal(2, fifo.LateCount);
            Assert.Equal(10, fifo.MaxLateness);
            Assert.Equal(19, fifo.ScheduledOrders[^1].FinishTime);
        }

        // SPT: B -> D -> A -> C | avgWait = 4.5, late = 1, maxLate = 3
        foreach (IScheduler sptScheduler in new IScheduler[]
        {
            new HeapScheduler(SchedulingStrategy.ShortestProcessingTime),
            new LinearScanScheduler(SchedulingStrategy.ShortestProcessingTime)
        })
        {
            ScheduleResult spt = sptScheduler.Schedule(orders);
            Assert.Equal(new[] { "B", "D", "A", "C" }, ExtractOrderIds(spt));
            Assert.Equal(4.5, spt.AverageWaitingTime, 6);
            Assert.Equal(1, spt.LateCount);
            Assert.Equal(3, spt.MaxLateness);
            Assert.Equal(19, spt.ScheduledOrders[^1].FinishTime);
        }

        // EDD: B -> A -> D -> C | avgWait = 5.25, late = 1, maxLate = 2
        foreach (IScheduler eddScheduler in new IScheduler[]
        {
            new HeapScheduler(SchedulingStrategy.EarliestDueDate),
            new LinearScanScheduler(SchedulingStrategy.EarliestDueDate)
        })
        {
            ScheduleResult edd = eddScheduler.Schedule(orders);
            Assert.Equal(new[] { "B", "A", "D", "C" }, ExtractOrderIds(edd));
            Assert.Equal(5.25, edd.AverageWaitingTime, 6);
            Assert.Equal(1, edd.LateCount);
            Assert.Equal(2, edd.MaxLateness);
            Assert.Equal(19, edd.ScheduledOrders[^1].FinishTime);
        }
    }

    [Fact]
    public void HeapAndLinearScan_Match100PercentAcross100RandomDatasetsAndAllStrategies()
    {
        for (int i = 0; i < 100; i++)
        {
            bool staticBatch = i < 50;
            int count = 5 + (i % 25);
            List<Order> orders = OrderDataGenerator.Generate(count, seed: 1000 + i, staticBatch);

            foreach (SchedulingStrategy strategy in AllStrategies)
            {
                ScheduleResult heapResult = new HeapScheduler(strategy).Schedule(orders);
                ScheduleResult linearResult = new LinearScanScheduler(strategy).Schedule(orders);

                AssertSchedulesEqual(heapResult, linearResult);
            }
        }
    }

    [Fact]
    public void BruteForceVerification_On30RandomStaticBatches_ConfirmsOptimalityOfSptAndEdd()
    {
        var sptScheduler = new HeapScheduler(SchedulingStrategy.ShortestProcessingTime);
        var eddScheduler = new HeapScheduler(SchedulingStrategy.EarliestDueDate);

        for (int i = 0; i < 30; i++)
        {
            int n = i < 15 ? 6 : 7;
            var rng = new Random(5000 + i);
            var orders = new List<Order>(n);

            // Sinh các lô đơn đầu ca với hạn chót vừa phải để có cả đúng hạn lẫn trễ hạn
            for (int j = 0; j < n; j++)
            {
                int priority = 6 - rng.Next(1, 6);
                int proc = rng.Next(2, 10);
                int deadline = proc + rng.Next(1, n * 4);
                orders.Add(new Order($"BF{j + 1}", priority, 0, proc, deadline));
            }

            BruteForceOptimalResult optimal = BruteForceVerifier.FindOptimal(orders);
            ScheduleResult spt = sptScheduler.Schedule(orders);
            ScheduleResult edd = eddScheduler.Schedule(orders);

            Assert.Equal(optimal.OptimalAverageWaitingTime, spt.AverageWaitingTime, 9);
            Assert.Equal(optimal.OptimalMaxLateness, edd.MaxLateness);
        }
    }

    [Fact]
    public void BruteForceVerifier_ValidatesMaxOrderCountAndStaticBatchPrecondition()
    {
        var nineOrders = OrderDataGenerator.Generate(9, seed: 77, staticBatch: true);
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
        Assert.Equal(expected.ScheduledOrders.Count, actual.ScheduledOrders.Count);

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
