using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.Schedulers;

public interface IScheduler
{
    string AlgorithmName { get; }
    string StrategyName { get; }
    ScheduleResult Schedule(IReadOnlyList<Order> orders);
}
