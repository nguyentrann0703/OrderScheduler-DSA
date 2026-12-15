using System.Text;
using OrderScheduler.Core.Benchmark;
using OrderScheduler.Core.Comparers;
using OrderScheduler.Core.IO;
using OrderScheduler.Core.Models;
using OrderScheduler.Core.Schedulers;

namespace OrderScheduler.App;

internal static class Program
{
    private const string StaticFile = "01_standard_4_orders.csv";
    private const string DynamicFile = "02_dynamic_5_orders.csv";

    public static int Main(string[] args)
    {
        Console.OutputEncoding = Console.InputEncoding = Encoding.UTF8;
        try
        {
            if (args.Length == 0) { RunInteractiveMenu(); return 0; }
            switch (args[0].ToLowerInvariant())
            {
                case "--help" or "-h" when args.Length == 1: PrintUsage(); break;
                case "--demo-standard" when args.Length == 1: RunExample(StaticFile); break;
                case "--demo-dynamic" or "--demo-edge" when args.Length == 1: RunExample(DynamicFile); break;
                case "--compare" when args.Length == 2: RunCompare(args[1]); break;
                case "--csv" when args.Length == 4: RunCsv(args[1], ParseStrategy(args[2]), ParseMethod(args[3])); break;
                case "--benchmark" when args.Length <= 2: RunBenchmark(args.Length == 2 ? args[1] : "docs/ket-qua-do"); break;
                default: PrintUsage(); return 1;
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine($"[LỖI] {ex.Message}"); return 1; }
    }

    private static void PrintUsage()
    {
        Console.WriteLine(
            "OrderScheduler — một bàn đóng gói xử lý trọn từng đơn\n" +
            "  --demo-standard             Ví dụ 4 đơn đến cùng lúc, ưu tiên cao trước\n" +
            "  --demo-dynamic              Ví dụ 5 đơn đến ở các thời điểm khác nhau\n" +
            "  --demo-edge                 Tên gọi cũ của --demo-dynamic\n" +
            "  --compare <csv>             So sánh bốn chiến lược\n" +
            "  --csv <csv> <chiến lược> <cách cài đặt>\n" +
            "    Chiến lược: fifo | priority | spt | edd\n" +
            "    Cách cài đặt: heap | linear | compare\n" +
            "  --benchmark [dir]           Đo thời gian thực thi và xuất CSV + metadata\n" +
            "  --help                      Hướng dẫn, không truyền cờ để mở menu");
    }

    private static void RunInteractiveMenu()
    {
        while (true)
        {
            Console.WriteLine("\n1. Chạy ví dụ 4 đơn đến cùng lúc\n" +
                "2. Chạy ví dụ 5 đơn đến ở các thời điểm khác nhau\n" +
                "3. So sánh bốn chiến lược\n4. Đọc dữ liệu từ tệp CSV\n5. Đo thời gian chạy\n0. Thoát");
            Console.Write("Chọn (0-5): ");
            string? choice = Console.ReadLine();
            if (choice is null || choice.Trim() == "0") return;
            try
            {
                switch (choice.Trim())
                {
                    case "1": RunExample(StaticFile); break;
                    case "2": RunExample(DynamicFile); break;
                    case "3":
                        Console.Write("Chọn bộ (1: 4 đơn đến cùng lúc, 2: 5 đơn đến khác lúc): ");
                        string? dataset = Console.ReadLine();
                        if (dataset is null) return;
                        RunCompare(ChooseDataset(dataset));
                        break;
                    case "4":
                        Console.Write("Đường dẫn CSV: "); string? path = Console.ReadLine();
                        if (path is null) return;
                        Console.Write("Chiến lược (1: FIFO, 2: Priority, 3: SPT, 4: EDD): ");
                        string? strategy = Console.ReadLine();
                        if (strategy is null) return;
                        Console.Write("Cách cài đặt (1: Binary Heap, 2: Danh sách tuyến tính, 3: Đối chiếu cả hai): ");
                        string? method = Console.ReadLine();
                        if (method is null) return;
                        path = path.Trim();
                        if (path.Length >= 2 && path[0] == '"' && path[^1] == '"') path = path[1..^1];
                        RunCsv(path, ParseStrategy(strategy), ParseMethod(method));
                        break;
                    case "5":
                        Console.Write("Thư mục xuất (Enter = docs/ket-qua-do): ");
                        string? dir = Console.ReadLine();
                        if (dir is null) return;
                        RunBenchmark(string.IsNullOrWhiteSpace(dir) ? "docs/ket-qua-do" : dir.Trim());
                        break;
                    default: Console.WriteLine("Vui lòng chọn từ 0 đến 5."); break;
                }
            }
            catch (Exception ex) { Console.WriteLine($"[LỖI] {ex.Message}"); }
        }
    }

    private static string ChooseDataset(string value)
    {
        switch (value.Trim())
        {
            case "1":
                return StaticFile;
            case "2":
                return DynamicFile;
            default:
                throw new ArgumentException("Chọn bộ 1 hoặc 2.");
        }
    }

    private static SchedulingStrategy ParseStrategy(string value)
    {
        switch (value.Trim().ToLowerInvariant())
        {
            case "1":
            case "fifo":
                return SchedulingStrategy.Fifo;
            case "2":
            case "priority":
                return SchedulingStrategy.HighestPriorityFirst;
            case "3":
            case "spt":
            case "sjf":
                return SchedulingStrategy.ShortestProcessingTime;
            case "4":
            case "edd":
            case "edf":
                return SchedulingStrategy.EarliestDueDate;
            default:
                throw new ArgumentException("Chiến lược phải là fifo, priority, spt hoặc edd.");
        }
    }

    private static string ParseMethod(string value)
    {
        switch (value.Trim().ToLowerInvariant())
        {
            case "1":
            case "heap":
                return "heap";
            case "2":
            case "linear":
                return "linear";
            case "3":
            case "compare":
                return "compare";
            default:
                throw new ArgumentException("Cách giải phải là heap, linear hoặc compare.");
        }
    }

    private static void RunExample(string file)
    {
        RunCsv(file, SchedulingStrategy.HighestPriorityFirst, "compare");
    }

    private static void RunCsv(string file, SchedulingStrategy strategy, string method)
    {
        var orders = CsvOrderLoader.LoadFromFile(ResolveDataPath(file));
        ConsoleTablePrinter.PrintOrdersTable("Dữ liệu đầu vào", orders);
        var result = method == "linear" ? new LinearScanScheduler(strategy).Schedule(orders) : new HeapScheduler(strategy).Schedule(orders);
        if (method == "compare") Verify(result, new LinearScanScheduler(strategy).Schedule(orders));
        ConsoleTablePrinter.PrintScheduleResult(result);
    }

    private static void RunCompare(string file)
    {
        var orders = CsvOrderLoader.LoadFromFile(ResolveDataPath(file));
        ConsoleTablePrinter.PrintOrdersTable("Dữ liệu đầu vào", orders);
        var results = new List<ScheduleResult>();
        var mismatches = new List<string>();
        foreach (var strategy in Enum.GetValues<SchedulingStrategy>())
        {
            var heap = new HeapScheduler(strategy).Schedule(orders);
            if (!ScheduleComparison.AreEquivalent(heap, new LinearScanScheduler(strategy).Schedule(orders)))
                mismatches.Add(heap.StrategyName);
            results.Add(heap);
        }
        if (mismatches.Count > 0)
            throw new InvalidOperationException($"[{string.Join(", ", mismatches)}] Binary Heap và Danh sách tuyến tính lệch dòng lịch hoặc chỉ số.");
        Console.WriteLine("Binary Heap và Danh sách tuyến tính: khớp cả lịch và chỉ số của bốn chiến lược.");
        ConsoleTablePrinter.PrintComparisonSummary("So sánh bốn chiến lược", results);
    }

    private static void Verify(ScheduleResult heap, ScheduleResult linear)
    {
        if (!ScheduleComparison.AreEquivalent(heap, linear))
            throw new InvalidOperationException($"[{heap.StrategyName}] Binary Heap và Danh sách tuyến tính lệch dòng lịch hoặc chỉ số.");
        Console.WriteLine($"[{heap.StrategyName}] Binary Heap và Danh sách tuyến tính: khớp cả lịch và chỉ số.");
    }

    private static void RunBenchmark(string outputDir)
    {
        string dataDir = Path.GetDirectoryName(ResolveDataPath(StaticFile))!;
        Console.WriteLine("Đang đo thời gian thực trôi qua của lập lịch (ms)...");
        var result = BenchmarkRunner.RunAll(outputDir, dataDir);
        Console.WriteLine($"Đã xuất:\n{result.ScalingCsvPath}\n{result.QualityCsvPath}\n{result.RawCsvPath}\n{result.MetadataPath}");
    }

    private static string ResolveDataPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (File.Exists(path)) return Path.GetFullPath(path);
        foreach (string root in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            for (var dir = new DirectoryInfo(root); dir is not null; dir = dir.Parent)
                foreach (string candidate in new[] { Path.Combine(dir.FullName, path), Path.Combine(dir.FullName, "data", path) })
                    if (File.Exists(candidate)) return candidate;
        throw new FileNotFoundException($"Không tìm thấy tệp CSV: {path}", path);
    }
}
