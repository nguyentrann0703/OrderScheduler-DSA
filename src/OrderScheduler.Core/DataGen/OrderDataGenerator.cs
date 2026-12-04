using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.DataGen;

public enum DatasetScenario { Random, SamePriority, PreSorted, ReverseSorted, FlashSalePeak }

public static class OrderDataGenerator
{
    private static readonly string[] Descriptions =
        { "Điện thoại", "Tai nghe", "Mỹ phẩm", "Áo khoác", "Bình giữ nhiệt", "Sạc dự phòng", "Sách", "Đồ bếp", "Giày chạy", "Bàn phím" };

    private static readonly string[] Channels =
        { "Shopee Express", "TikTok Shop", "Lazada Instant", "Shopee", "Web VIP", "Standard" };

    public static List<Order> Generate(int count, DatasetScenario scenario, int seed, bool staticBatch = false)
    {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), count, "Số lượng đơn không được âm.");
        var orders = new List<Order>(count);
        if (count == 0) return orders;

        var rng = new Random(seed);
        switch (scenario)
        {
            case DatasetScenario.Random or DatasetScenario.SamePriority:
                int maxArr = Math.Max(10, count * 2);
                for (int i = 0; i < count; i++)
                {
                    int arr = staticBatch ? 0 : rng.Next(0, maxArr + 1);
                    int prio = scenario == DatasetScenario.SamePriority ? 3 : rng.Next(1, 6);
                    int proc = rng.Next(1, 13);
                    orders.Add(NewOrder(i + 1, prio, arr, proc, arr + proc + rng.Next(2, 25), rng));
                }
                break;

            case DatasetScenario.PreSorted:
                for (int i = 0; i < count; i++)
                {
                    int arr = staticBatch ? 0 : i * 2;
                    int proc = 1 + (i * 11) / Math.Max(1, count);
                    int prio = count == 1 ? 5 : 5 - (i * 4) / (count - 1);
                    orders.Add(NewOrder(i + 1, prio, arr, proc, arr + proc + 5 + i, rng));
                }
                break;

            case DatasetScenario.ReverseSorted:
                for (int i = 0; i < count; i++)
                {
                    int arr = staticBatch ? 0 : i / 4;
                    int proc = count == 1 ? 5 : 15 - (i * 14) / (count - 1);
                    int prio = count == 1 ? 3 : 1 + (i * 4) / (count - 1);
                    orders.Add(NewOrder(i + 1, prio, arr, proc, arr + proc + (count - i) + 2, rng));
                }
                break;

            case DatasetScenario.FlashSalePeak:
                GenerateFlashSale(orders, count, rng, staticBatch);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Kịch bản không hợp lệ.");
        }

        return orders;
    }

    private static void GenerateFlashSale(List<Order> orders, int count, Random rng, bool staticBatch)
    {
        // Chia 2 đợt cao điểm có khoảng vắng ở giữa để kiểm chứng nhảy đồng hồ
        int w1 = (count + 1) / 2, w2 = count - w1;
        int w1Win = Math.Max(4, w1 / 2), w2Win = Math.Max(4, w2 / 2);
        long w1Proc = 0;

        for (int i = 0; i < w1; i++)
        {
            (int arr, int prio, int proc, int dl) = i switch
            {
                0 when w1 >= 2 => (0, 2, 8, 22),
                1 when w1 >= 2 => (staticBatch ? 0 : 2, 5, 3, 12),
                _ => WaveOrder(w1Win, 0, rng, staticBatch)
            };
            w1Proc += proc;
            orders.Add(NewOrder(i + 1, prio, arr, proc, dl, rng));
        }

        int w2Start = staticBatch ? 0 : (int)Math.Min(int.MaxValue - w2Win - 100, w1Win + w1Proc + 20);
        for (int j = 0; j < w2; j++)
        {
            var (arr, prio, proc, dl) = WaveOrder(w2Win, w2Start, rng, staticBatch);
            orders.Add(NewOrder(w1 + j + 1, prio, arr, proc, dl, rng));
        }
    }

    private static (int arr, int prio, int proc, int dl) WaveOrder(int win, int offset, Random rng, bool staticBatch)
    {
        int arr = staticBatch ? 0 : offset + rng.Next(0, win + 1);
        int prio = rng.Next(1, 6);
        int proc = rng.Next(2, 12);
        return (arr, prio, proc, arr + proc + rng.Next(3, 18));
    }

    private static Order NewOrder(int idx, int prio, int arr, int proc, int dl, Random rng)
        => new($"FS{idx:D4}", prio, arr, proc, dl, Descriptions[rng.Next(Descriptions.Length)], Channels[rng.Next(Channels.Length)]);
}
