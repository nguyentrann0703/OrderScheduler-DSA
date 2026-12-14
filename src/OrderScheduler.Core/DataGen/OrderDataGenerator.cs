using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.DataGen;

public static class OrderDataGenerator
{
    private static readonly string[] Descriptions =
        { "Điện thoại", "Tai nghe", "Mỹ phẩm", "Áo khoác", "Bình giữ nhiệt", "Sạc dự phòng", "Sách", "Đồ bếp", "Giày chạy", "Bàn phím" };
    private static readonly string[] Channels =
        { "Shopee Express", "TikTok Shop", "Lazada Instant", "Shopee", "Web VIP", "Standard" };

    public static List<Order> Generate(int count, int seed, bool staticBatch = false)
    {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "Số lượng đơn không được âm.");
        var orders = new List<Order>(count);
        var rng = new Random(seed);
        int maxArrival = Math.Max(10, checked(count * 2));
        for (int i = 0; i < count; i++)
        {
            int arrival = staticBatch ? 0 : rng.Next(0, checked(maxArrival + 1));
            int priority = 6 - rng.Next(1, 6), processing = rng.Next(1, 13);
            orders.Add(new Order($"FS{i + 1:D4}", priority, arrival, processing, arrival + processing + rng.Next(2, 25),
                Descriptions[rng.Next(Descriptions.Length)], Channels[rng.Next(Channels.Length)]));
        }
        return orders;
    }
}
