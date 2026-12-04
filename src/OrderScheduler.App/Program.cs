using System.Globalization;
using System.Text;
using OrderScheduler.Core.Benchmark;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.IO;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.App;

internal static class Program
{
    private static readonly SchedulingStrategy[] AllStrategies =
        { SchedulingStrategy.Fifo, SchedulingStrategy.HighestPriorityFirst, SchedulingStrategy.ShortestJobFirst, SchedulingStrategy.EarliestDeadlineFirst };

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Console.InputEncoding = Encoding.UTF8;
        try
        {
            if (args.Length == 0) { RunInteractiveMenu(); return 0; }

            switch (args[0].Trim().ToLowerInvariant())
            {
                case "--help" or "-h": PrintUsage(); return 0;
                case "--demo-standard": RunStandardDemo(); return 0;
                case "--demo-edge": RunEdgeDemo(); return 0;
                case "--compare" when args.Length >= 2: RunCompare(args[1], showBruteForce: false, checkOneTimeSort: true); return 0;
                case "--moore" when args.Length >= 2: return RunMooreComparison(args[1]);
                case "--benchmark": RunBenchmark(args.Length >= 2 ? args[1] : "docs/ket-qua-do"); return 0;
                default:
                    Console.Error.WriteLine($"Lệnh không hợp lệ hoặc thiếu tham số: {string.Join(' ', args)}");
                    PrintUsage(); return 1;
            }
        }
        catch (Exception ex) { Console.Error.WriteLine($"[LỖI] {ex.Message}"); return 1; }
    }

    private static void PrintUsage() => Console.WriteLine(
        "OrderScheduler-DSA — Lập lịch đóng gói đơn hàng kho TMĐT\n" +
        "  --demo-standard   Demo chuẩn 6 đơn (FIFO, Priority, SJF, EDF, Moore-Hodgson)\n" +
        "  --demo-edge       Demo ca biên (nhảy đồng hồ, đến động & luật phá hòa)\n" +
        "  --compare <csv>   So sánh 4 chiến lược + đối chiếu Heap vs LinearScan\n" +
        "  --moore <csv>     Đối chiếu EDF vs Moore-Hodgson trên lô đầu ca\n" +
        "  --benchmark [dir] Chạy đo hiệu năng Release và xuất 3 file CSV (mặc định docs/ket-qua-do)\n" +
        "  --help            Hiển thị hướng dẫn (không truyền cờ để mở menu)");

    private static void RunInteractiveMenu()
    {
        while (true)
        {
            PrintBanner("ORDER SCHEDULER DSA - KHO ĐÓNG GÓI THƯƠNG MẠI ĐIỆN TỬ (UEH)");
            Console.WriteLine("  1. Demo chuẩn bảo vệ (data/02_warehouse_6_orders.csv)\n" +
                              "  2. Kiểm chứng 4 đơn tính tay (data/01_standard_4_orders.csv)\n" +
                              "  3. Demo ca biên, nhảy đồng hồ & phá hòa (data/07 & data/10)\n" +
                              "  4. Đối chiếu EDF vs Moore-Hodgson + Vét cạn (data/09)\n" +
                              "  5. So sánh 4 chiến lược trên file CSV bất kỳ\n" +
                              "  6. Đối chiếu EDF vs Moore-Hodgson trên file CSV bất kỳ\n" +
                              "  7. Liệt kê các file CSV mẫu trong data/\n" +
                              "  8. Chạy đo hiệu năng (Benchmark -> 3 file CSV)\n  0. Thoát");
            Console.Write("Chọn (0-8): ");
            string? choice = Console.ReadLine();
            if (choice is null) break;

            try
            {
                switch (choice.Trim())
                {
                    case "1": RunStandardDemo(); break;
                    case "2": RunCompare("data/01_standard_4_orders.csv", showBruteForce: true, checkOneTimeSort: true); break;
                    case "3": RunEdgeDemo(); break;
                    case "4": RunMooreComparison("data/09_edf_vs_moore_hodgson.csv"); break;
                    case "5": Console.Write("Đường dẫn CSV: "); RunPrompt(p => RunCompare(p, false, true)); break;
                    case "6": Console.Write("Đường dẫn CSV đầu ca: "); RunPrompt(p => RunMooreComparison(p)); break;
                    case "7": ListDataFiles(); break;
                    case "8": Console.Write("Thư mục xuất CSV (Enter = docs/ket-qua-do): "); string? d = Console.ReadLine(); RunBenchmark(string.IsNullOrWhiteSpace(d) ? "docs/ket-qua-do" : d.Trim()); break;
                    case "0": return;
                    default: Console.WriteLine("Vui lòng nhập số từ 0 đến 8."); break;
                }
            }
            catch (Exception ex) { Console.WriteLine($"[LỖI] {ex.Message}"); }
        }
    }

    private static void RunStandardDemo()
    {
        RunCompare("data/02_warehouse_6_orders.csv", showBruteForce: true, checkOneTimeSort: false,
            customTitle: "DEMO CHUẨN BẢO VỆ: BỘ 6 ĐƠN KHO TMĐT (ArrivalTime = 0)");
        Console.WriteLine("\n[Kiểm chứng] HeapScheduler và LinearScanScheduler trùng khớp 100% ở cả 4 chiến lược; FifoQueueScheduler trùng khớp FIFO.");
    }

    private static void RunEdgeDemo()
    {
        PrintBanner("DEMO CA BIÊN: NHẢY ĐỒNG HỒ, ĐẾN ĐỘNG & PHÁ HÒA");

        List<Order> gapOrders = CsvOrderLoader.LoadFromFile(ResolveDataPath("data/07_idle_gap_clock_jump.csv"));
        ConsoleTablePrinter.PrintOrdersTable("Bộ 07: Khoảng trống thời gian & đơn đến giữa chừng", gapOrders);
        var edgeSummary = new List<ScheduleResult>();
        foreach (SchedulingStrategy s in new[] { SchedulingStrategy.HighestPriorityFirst, SchedulingStrategy.ShortestJobFirst })
        {
            ScheduleResult heap = RunAndVerifyHeap(gapOrders, s);
            ScheduleResult sort = new OneTimeSortScheduler(s).Schedule(gapOrders);
            edgeSummary.Add(heap);
            edgeSummary.Add(sort);
            ConsoleTablePrinter.PrintScheduleResult(heap);
            ConsoleTablePrinter.PrintScheduleResult(sort);
            Console.WriteLine($"-> {heap.StrategyName}: Heap == LinearScan | Heap vs OneTimeSort = {(SchedulesMatch(heap, sort) ? "Khớp" : "KHÁC (do đơn đến động)")}");
        }
        ConsoleTablePrinter.PrintComparisonSummary("SO SÁNH HEAP VS ONE-TIME SORT KHI CÓ ĐƠN ĐẾN DẦN", edgeSummary);

        List<Order> tieOrders = CsvOrderLoader.LoadFromFile(ResolveDataPath("data/10_tie_breaker_check.csv"));
        ConsoleTablePrinter.PrintOrdersTable("Bộ 10: Luật phá hòa (ArrivalTime -> OrderId)", tieOrders);
        var tieSummary = AllStrategies.Select(s => { var h = RunAndVerifyHeap(tieOrders, s); ConsoleTablePrinter.PrintScheduleResult(h); return h; }).ToList();
        ConsoleTablePrinter.PrintComparisonSummary("TỔNG HỢP LUẬT PHÁ HÒA TRÊN BỘ 10", tieSummary);
    }

    private static void RunCompare(string inputPath, bool showBruteForce, bool checkOneTimeSort, string? customTitle = null)
    {
        string path = ResolveDataPath(inputPath);
        List<Order> orders = CsvOrderLoader.LoadFromFile(path);
        PrintBanner(customTitle ?? $"SO SÁNH CHIẾN LƯỢC TRÊN: {path}");
        ConsoleTablePrinter.PrintOrdersTable("Dữ liệu đầu vào", orders);

        var summary = new List<ScheduleResult>();
        ScheduleResult queue = new FifoQueueScheduler().Schedule(orders);

        foreach (SchedulingStrategy s in AllStrategies)
        {
            ScheduleResult heap = RunAndVerifyHeap(orders, s);
            ScheduleResult shown = s == SchedulingStrategy.Fifo ? queue : heap;
            if (s == SchedulingStrategy.Fifo) VerifyEquivalent(queue, heap);
            summary.Add(shown);
            ConsoleTablePrinter.PrintScheduleResult(shown);

            if (checkOneTimeSort)
            {
                ScheduleResult sort = new OneTimeSortScheduler(s).Schedule(orders);
                bool sameSort = SchedulesMatch(heap, sort);
                Console.WriteLine($"[{heap.StrategyName}] Heap == LinearScan | Heap vs OneTimeSort = {(sameSort ? "KHỚP" : "KHÁC (ArrivalTime > 0)")}");
                if (!sameSort) summary.Add(sort);
            }
        }

        if (orders.All(o => o.ArrivalTime == 0))
        {
            var moore = new MooreHodgsonScheduler().Schedule(orders);
            summary.Add(moore);
            ConsoleTablePrinter.PrintScheduleResult(moore);
        }

        ConsoleTablePrinter.PrintComparisonSummary("BẢNG SO SÁNH TỔNG HỢP", summary);
        if (showBruteForce) PrintBruteForce(orders);
    }

    private static int RunMooreComparison(string inputPath)
    {
        string path = ResolveDataPath(inputPath);
        List<Order> orders = CsvOrderLoader.LoadFromFile(path);
        PrintBanner($"ĐỐI CHIẾU EDF VS MOORE-HODGSON: {path}");
        ConsoleTablePrinter.PrintOrdersTable("Dữ liệu lô đơn đầu ca", orders);

        ScheduleResult edf = new HeapScheduler(SchedulingStrategy.EarliestDeadlineFirst).Schedule(orders);
        ScheduleResult moore;
        try { moore = new MooreHodgsonScheduler().Schedule(orders); }
        catch (ArgumentException ex) { Console.Error.WriteLine($"[KHÔNG ÁP DỤNG ĐƯỢC] {ex.Message}"); return 1; }

        ConsoleTablePrinter.PrintScheduleResult(edf);
        ConsoleTablePrinter.PrintScheduleResult(moore);
        ConsoleTablePrinter.PrintComparisonSummary("SO SÁNH TRỰC TIẾP: EDF VS MOORE-HODGSON", new[] { edf, moore });
        Console.WriteLine($"\nNhận xét: EDF có {edf.LateCount} đơn trễ (Max Trễ = {edf.MaxLateness}), Moore-Hodgson có {moore.LateCount} đơn trễ (Max Trễ = {moore.MaxLateness}).");
        PrintBruteForce(orders);
        return 0;
    }

    private static void RunBenchmark(string outputDir)
    {
        string dataDir = Path.GetDirectoryName(ResolveDataPath("data/01_standard_4_orders.csv"))!;
        Console.WriteLine($"Đang chạy benchmark -> {Path.GetFullPath(outputDir)} ...");
        BenchmarkSummary s = BenchmarkRunner.RunAll(outputDir, dataDir);
        Console.WriteLine($"Hoàn tất! Đã xuất 3 file CSV:\n  - {s.ScalingCsvPath}\n  - {s.ScenariosCsvPath}\n  - {s.QualityStaticCsvPath}");
    }

    private static void ListDataFiles()
    {
        string dataDir = Path.GetDirectoryName(ResolveDataPath("data/01_standard_4_orders.csv"))!;
        foreach (string file in Directory.GetFiles(dataDir, "*.csv").OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            Console.WriteLine($"  - {Path.GetFileName(file)} ({CsvOrderLoader.LoadFromFile(file).Count} đơn)");
    }

    private static string ResolveDataPath(string inputPath)
    {
        if (File.Exists(inputPath)) return Path.GetFullPath(inputPath);
        foreach (string root in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            for (var dir = new DirectoryInfo(root); dir is not null; dir = dir.Parent)
                foreach (string candidate in new[] { Path.Combine(dir.FullName, inputPath), Path.Combine(dir.FullName, "data", inputPath) })
                    if (File.Exists(candidate)) return candidate;

        throw new FileNotFoundException($"Không tìm thấy file CSV: {inputPath}", inputPath);
    }

    private static ScheduleResult RunAndVerifyHeap(IReadOnlyList<Order> orders, SchedulingStrategy s)
    {
        ScheduleResult heap = new HeapScheduler(s).Schedule(orders);
        VerifyEquivalent(heap, new LinearScanScheduler(s).Schedule(orders));
        return heap;
    }

    private static void PrintBruteForce(IReadOnlyList<Order> orders)
    {
        if (orders.Count == 0 || orders.Count > BruteForceVerifier.MaxSupportedOrders) return;
        BruteForceOptimalResult opt = BruteForceVerifier.FindOptimal(orders);
        Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
            "Kiểm chứng vét cạn ({0} hoán vị): Chờ TB tối ưu (SJF) = {1:F2}, Max Trễ tối ưu (EDF) = {2}, Đơn trễ tối thiểu (Moore-Hodgson) = {3}.",
            opt.PermutationsChecked, opt.OptimalAverageWaitingTime, opt.OptimalMaxLateness, opt.OptimalLateCount));
    }

    private static void VerifyEquivalent(ScheduleResult a, ScheduleResult b)
    {
        if (!SchedulesMatch(a, b))
            throw new InvalidOperationException($"Sai lệch lịch trình giữa {a.AlgorithmName} và {b.AlgorithmName} ({a.StrategyName}).");
    }

    private static bool SchedulesMatch(ScheduleResult a, ScheduleResult b) =>
        a.ScheduledOrders.Count == b.ScheduledOrders.Count &&
        a.ScheduledOrders.Zip(b.ScheduledOrders).All(p =>
            p.First.Order.OrderId == p.Second.Order.OrderId && p.First.StartTime == p.Second.StartTime && p.First.FinishTime == p.Second.FinishTime);

    private static void RunPrompt(Action<string> action) { string? s = Console.ReadLine(); if (!string.IsNullOrWhiteSpace(s)) action(s.Trim()); }
    private static void PrintBanner(string title) => Console.WriteLine($"\n======================================================================\n  {title}\n======================================================================");
}
