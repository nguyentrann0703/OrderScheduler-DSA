using System;
using System.Collections.Generic;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.IO;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Tests;

public sealed class SimulationEdgeCaseTests
{
    [Fact]
    public void EmptyOrderList_AllSchedulersReturnEmptyResultWithoutError()
    {
        var empty = Array.Empty<Order>();
        IScheduler[] schedulers =
        {
            new FifoQueueScheduler(),
            new HeapScheduler(SchedulingStrategy.HighestPriorityFirst),
            new LinearScanScheduler(SchedulingStrategy.ShortestJobFirst),
            new OneTimeSortScheduler(SchedulingStrategy.EarliestDeadlineFirst),
            new MooreHodgsonScheduler()
        };

        foreach (IScheduler scheduler in schedulers)
        {
            ScheduleResult result = scheduler.Schedule(empty);
            Assert.Empty(result.ScheduledOrders);
            Assert.Equal(0, result.TotalOrders);
            Assert.Equal(0.0, result.AverageWaitingTime);
            Assert.Equal(0, result.MaxLateness);
            Assert.Equal(0, result.LateCount);
            Assert.Equal(0, result.TotalLateness);
        }
    }

    [Fact]
    public void SingleOrder_ZeroAndNonZeroArrival_SchedulesProperly()
    {
        var zeroArrival = new[] { new Order("S1", 3, 0, 5, 6) };
        var delayedArrival = new[] { new Order("S2", 3, 12, 4, 15) };

        ScheduleResult r0 = new HeapScheduler(SchedulingStrategy.Fifo).Schedule(zeroArrival);
        Assert.Single(r0.ScheduledOrders);
        Assert.Equal(0, r0.ScheduledOrders[0].StartTime);
        Assert.Equal(5, r0.ScheduledOrders[0].FinishTime);

        ScheduleResult r12 = new HeapScheduler(SchedulingStrategy.Fifo).Schedule(delayedArrival);
        Assert.Single(r12.ScheduledOrders);
        Assert.Equal(12, r12.ScheduledOrders[0].StartTime);
        Assert.Equal(16, r12.ScheduledOrders[0].FinishTime);
        Assert.Equal(0, r12.ScheduledOrders[0].WaitingTime);
        Assert.Equal(1, r12.ScheduledOrders[0].Lateness);
    }

    [Fact]
    public void IdleGapAndArrivalDuringPacking_DoesNotPreemptAndJumpsClock()
    {
        var orders = new List<Order>
        {
            new("O1", 1, 0, 6, 10),
            new("O2", 5, 2, 3, 8),   // Đến ở phút 2 khi O1 đang chạy tới phút 6
            new("O3", 5, 20, 4, 25)  // Sau khi O2 xong ở phút 9, bàn rảnh 11 phút rồi nhảy tới 20
        };

        ScheduleResult result = new HeapScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(orders);

        Assert.Equal(new[] { "O1", "O2", "O3" }, new[]
        {
            result.ScheduledOrders[0].Order.OrderId,
            result.ScheduledOrders[1].Order.OrderId,
            result.ScheduledOrders[2].Order.OrderId
        });

        Assert.Equal(0, result.ScheduledOrders[0].StartTime);
        Assert.Equal(6, result.ScheduledOrders[0].FinishTime);
        Assert.Equal(6, result.ScheduledOrders[1].StartTime);
        Assert.Equal(4, result.ScheduledOrders[1].WaitingTime);
        Assert.Equal(20, result.ScheduledOrders[2].StartTime);
        Assert.Equal(11, result.ScheduledOrders[2].StartTime - result.ScheduledOrders[1].FinishTime);
    }

    [Fact]
    public void TieBreaker_PrefersEarlierArrivalThenOrdinalOrderId()
    {
        var orders = new List<Order>
        {
            new("B02", 4, 2, 5, 20),
            new("A10", 4, 0, 5, 20),
            new("A02", 4, 0, 5, 20),
            new("B01", 4, 2, 5, 20)
        };

        // Tại t = 0 chỉ có A10, A02 -> A02 thắng nhờ OrderId.
        // Khi A02 xong ở t = 5, tập sẵn sàng gồm A10 (arr=0), B01 (arr=2), B02 (arr=2) -> cùng Priority=4 nên A10 thắng nhờ ArrivalTime=0!
        ScheduleResult result = new HeapScheduler(SchedulingStrategy.HighestPriorityFirst).Schedule(orders);
        Assert.Equal(new[] { "A02", "A10", "B01", "B02" }, new[]
        {
            result.ScheduledOrders[0].Order.OrderId,
            result.ScheduledOrders[1].Order.OrderId,
            result.ScheduledOrders[2].Order.OrderId,
            result.ScheduledOrders[3].Order.OrderId
        });
    }

    [Fact]
    public void OrderConstructor_RejectsInvalidDomainValues()
    {
        Assert.Throws<ArgumentException>(() => new Order("   ", 3, 0, 5, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Order("O1", 0, 0, 5, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Order("O1", 6, 0, 5, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Order("O1", 3, -1, 5, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Order("O1", 3, 0, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Order("O1", 3, 0, -2, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Order("O1", 3, 0, 5, -1));
    }

    [Theory]
    [InlineData("OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\nO1,3,0,0,10,Desc,Shopee")]
    [InlineData("OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\nO1,3,0,-5,10,Desc,Shopee")]
    [InlineData("OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\nO1,0,0,5,10,Desc,Shopee")]
    [InlineData("OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\nO1,6,0,5,10,Desc,Shopee")]
    [InlineData("OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\nO1,3,-1,5,10,Desc,Shopee")]
    [InlineData("OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\nO1,3,0,5,-2,Desc,Shopee")]
    [InlineData("OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\nO1,3,0,5,10,Desc1,Shopee\nO1,4,1,3,9,Desc2,Web")]
    [InlineData("OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\n,3,0,5,10,Desc,Shopee")]
    [InlineData("OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\nO1,3,0,5,10,Only6Columns")]
    [InlineData("WrongHeader,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel\nO1,3,0,5,10,Desc,Shopee")]
    public void CsvOrderLoader_InvalidCsvContent_ThrowsArgumentException(string invalidCsv)
    {
        Assert.Throws<ArgumentException>(() => CsvOrderLoader.LoadFromText(invalidCsv));
    }

    [Fact]
    public void CsvOrderLoader_HeaderOnlyAndBomWithBlankLines_ParseProperly()
    {
        List<Order> empty = CsvOrderLoader.LoadFromText(CsvOrderLoader.ExpectedHeader + "\n");
        Assert.Empty(empty);

        string bomCsv =
            "\uFEFF" + CsvOrderLoader.ExpectedHeader + "\r\n" +
            "\r\n" +
            "Q1,5,0,4,10,Combo mỹ phẩm dưỡng da,Shopee Express\r\n" +
            "   \r\n";

        List<Order> parsed = CsvOrderLoader.LoadFromText(bomCsv);
        Assert.Single(parsed);
        Assert.Equal("Q1", parsed[0].OrderId);
        Assert.Equal("Combo mỹ phẩm dưỡng da", parsed[0].Description);
        Assert.Equal("Shopee Express", parsed[0].Channel);

        string tempPath = Path.Combine(Path.GetTempPath(), $"orders_roundtrip_{Guid.NewGuid():N}.csv");
        try
        {
            CsvOrderLoader.SaveToFile(tempPath, parsed);
            List<Order> reloaded = CsvOrderLoader.LoadFromFile(tempPath);
            Assert.Single(reloaded);
            Assert.Equal("Q1", reloaded[0].OrderId);
            Assert.Equal("Combo mỹ phẩm dưỡng da", reloaded[0].Description);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }
}
