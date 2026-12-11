using System;
using System.Collections.Generic;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.DataGen;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.Tests;

public sealed class MooreHodgsonTests
{
    [Fact]
    public void Counterexample_MooreHodgsonProducesFewerLateOrdersThanEdf()
    {
        var orders = new List<Order>
        {
            new("DH01", 5, 0, 5, 6),
            new("DH02", 4, 0, 4, 7),
            new("DH03", 3, 0, 3, 8),
            new("DH04", 3, 0, 3, 10),
            new("DH05", 2, 0, 3, 13)
        };

        ScheduleResult edf = new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst).Schedule(orders);
        ScheduleResult moore = new MooreHodgsonScheduler().Schedule(orders);

        Assert.Equal(4, edf.LateCount);
        Assert.Equal(5, edf.MaxLateness);

        Assert.Equal(1, moore.LateCount);
        Assert.True(moore.LateCount < edf.LateCount);
        Assert.Equal(12, moore.MaxLateness);
        Assert.Equal("DH01", moore.ScheduledOrders[4].Order.OrderId);
    }

    [Fact]
    public void MooreHodgson_ThrowsArgumentException_WhenAnyArrivalTimeIsPositive()
    {
        var dynamicBatch = OrderDataGenerator.Generate(6, DatasetScenario.Random, seed: 99, staticBatch: false);
        Assert.Contains(dynamicBatch, o => o.ArrivalTime > 0);

        Assert.Throws<ArgumentException>(() => new MooreHodgsonScheduler().Schedule(dynamicBatch));
    }

    [Fact]
    public void MooreHodgson_AllOnTimeAndAllLateEdgeCases()
    {
        var allOnTime = new List<Order>
        {
            new("M1", 3, 0, 2, 5),
            new("M2", 3, 0, 3, 6),
            new("M3", 3, 0, 2, 10)
        };
        ScheduleResult onTimeResult = new MooreHodgsonScheduler().Schedule(allOnTime);
        Assert.Equal(0, onTimeResult.LateCount);

        var allInfeasible = new List<Order>
        {
            new("X1", 3, 0, 5, 2),
            new("X2", 3, 0, 6, 3),
            new("X3", 3, 0, 7, 4)
        };
        ScheduleResult allLateResult = new MooreHodgsonScheduler().Schedule(allInfeasible);
        Assert.Equal(3, allLateResult.LateCount);
    }
}
