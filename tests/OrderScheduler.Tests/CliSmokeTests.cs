using System.Diagnostics;
using System.Reflection;
using OrderScheduler.Core.IO;

namespace OrderScheduler.Tests;

public sealed class CliSmokeTests
{
    private static (int Code, string Output) Run(string input, params string[] arguments)
        => RunWithLocale(input, "en_US.UTF-8", arguments);

    private static (int Code, string Output) RunWithLocale(string input, string locale, params string[] arguments)
    {
        string root = Directory.GetParent(DatasetFilesTests.GetDataDirectory())!.FullName;
        string config = typeof(CliSmokeTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        string dll = Path.Combine(root, "src/OrderScheduler.App/bin", config, "net10.0/OrderScheduler.App.dll");
        var info = new ProcessStartInfo("dotnet") { WorkingDirectory = Path.GetTempPath(), RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        info.Environment["LANG"] = info.Environment["LC_ALL"] = locale;
        info.ArgumentList.Add(dll);
        foreach (string argument in arguments) info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.StandardInput.Write(input);
        process.StandardInput.Close();
        if (!process.WaitForExit(10000)) { process.Kill(true); throw new TimeoutException("CLI không kết thúc khi EOF."); }
        return (process.ExitCode, stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult());
    }

    [Theory]
    [InlineData("--demo-standard", 4)]
    [InlineData("--demo-dynamic", 5)]
    [InlineData("--demo-edge", 5)]
    public void Examples_FromAnotherDirectoryShowOneScheduleAndRealParity(string flag, int count)
    {
        var result = Run("", flag);
        Assert.Equal(0, result.Code);
        Assert.Contains($"Tổng: {count} đơn", result.Output);
        Assert.Contains("khớp cả lịch và chỉ số", result.Output);
        Assert.Equal(1, result.Output.Split("Thời gian chờ trung bình:").Length - 1);
        Assert.DoesNotContain("HeapScheduler", result.Output);
        Assert.DoesNotContain("LinearScanScheduler", result.Output);
    }

    [Fact]
    public void CsvWithSpaceInPath_AllMethodsAndStrategiesWorkAndMalformedInputFails()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"ordersched cli {Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        string csv = Path.Combine(dir, "đơn hàng.csv");
        try
        {
            File.Copy(Path.Combine(DatasetFilesTests.GetDataDirectory(), "02_dynamic_5_orders.csv"), csv);
            foreach (string strategy in new[] { "fifo", "priority", "spt", "edd" })
                foreach (string method in new[] { "heap", "linear", "compare" })
                {
                    var result = Run("", "--csv", csv, strategy, method);
                    Assert.Equal(0, result.Code);
                    string? alias = strategy switch { "spt" => "sjf", "edd" => "edf", _ => null };
                    if (alias is not null)
                        Assert.Equal(result, Run("", "--csv", csv, alias, method));
                }
            File.WriteAllText(csv, CsvOrderLoader.ExpectedHeader + "\nA,9,0,2,5,Đơn A,Kênh");
            var invalid = Run("", "--csv", csv, "priority", "compare");
            Assert.Equal(1, invalid.Code);
            Assert.Contains("[LỖI]", invalid.Output);
            Assert.Equal(1, Run("", "--csv", csv, "unknown", "heap").Code);
            Assert.Equal(1, Run("", "--unknown").Code);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void MenuCsv_HandlesPairedOuterQuotesAroundUnicodePathButRejectsUnpairedQuotes()
    {
        string dir = Path.Combine(Path.GetTempPath(), $"ordersched menu {Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        string csv = Path.Combine(dir, "dữ liệu đóng gói.csv");
        try
        {
            File.Copy(Path.Combine(DatasetFilesTests.GetDataDirectory(), "02_dynamic_5_orders.csv"), csv);
            foreach (string pasted in new[] { csv, $"  {csv}  ", $"  \"{csv}\"  " })
            {
                var result = Run($"4\n{pasted}\n2\n3\n0\n");
                Assert.Equal(0, result.Code);
                Assert.DoesNotContain("[LỖI]", result.Output);
                Assert.Contains("Tổng: 5 đơn", result.Output);
                Assert.Contains("khớp cả lịch và chỉ số", result.Output);
                Assert.Equal(1, result.Output.Split("Thời gian chờ trung bình:").Length - 1);
            }
            foreach (string pasted in new[] { $"\"{csv}", $"{csv}\"" })
            {
                var invalid = Run($"4\n{pasted}\n2\n3\n0\n");
                Assert.Contains("[LỖI]", invalid.Output);
                Assert.DoesNotContain("Thời gian chờ trung bình:", invalid.Output);
            }
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData("")]
    [InlineData("3\n")]
    [InlineData("4\n")]
    [InlineData("4\nmissing.csv\n")]
    [InlineData("4\nmissing.csv\n2\n")]
    [InlineData("5\n")]
    public void Menu_EofAtEveryPromptTerminates(string input) => Assert.Equal(0, Run(input).Code);

    [Fact]
    public void Menu_RecoversFromBadChoicesAndComparesBothDatasets()
    {
        var menu = Run("x\n3\n9\n3\n1\n3\n2\n0\n");
        Assert.Equal(0, menu.Code);
        Assert.Contains("Vui lòng chọn", menu.Output);
        Assert.Contains("[LỖI]", menu.Output);
        Assert.Equal(2, menu.Output.Split("khớp cả lịch và chỉ số").Length - 1);
        Assert.DoesNotContain("ms", menu.Output);
        Assert.Equal(0, Run("", "--compare", "01_standard_4_orders.csv").Code);
        Assert.Equal(0, Run("", "--help").Code);
    }

    [Theory]
    [InlineData("en_US.UTF-8")]
    [InlineData("de_DE.UTF-8")]
    public void DynamicPriority_ShowsReportColumnsAndVietnameseMetricsRegardlessOfLocale(string locale)
    {
        var result = RunWithLocale("", locale, "--demo-dynamic");
        Assert.Equal(0, result.Code);
        Assert.Contains("Lịch xử lý — Priority · Binary Heap", result.Output);
        Assert.Contains("Thời gian chờ trung bình: 3,00 phút", result.Output);
        Assert.Contains("Độ trễ lớn nhất: 3 phút", result.Output);
        Assert.Contains("Tổng độ trễ: 3 phút", result.Output);
        Assert.Contains("Số đơn trễ hạn: 1/5", result.Output);
        var rows = TableRows(result.Output);
        Assert.Equal(new[] { "Mã đơn", "Mức ưu tiên", "Thời điểm đến", "Thời gian xử lý", "Hạn hoàn thành" }, rows[0]);
        Assert.Equal(new[] { "A", "B", "C", "E", "D" }, rows.Skip(1).Take(5).Select(row => row[0]));
        Assert.Equal(new[] { "Thứ tự", "Mã đơn", "Đến", "Bắt đầu", "Hoàn thành", "Chờ", "Hạn", "Trễ", "Trạng thái" }, rows[6]);
        Assert.Equal(new[] { "A", "C", "B", "D", "E" }, rows.Skip(7).Select(row => row[1]));
        Assert.Equal(new[] { "5", "E", "15", "19", "21", "4", "18", "3", "Trễ hạn" }, rows[^1]);
        Assert.DoesNotContain("Kênh", result.Output);
        Assert.DoesNotContain("Mô tả", result.Output);
        Assert.Contains("thời gian: phút", result.Output);
    }

    [Theory]
    [InlineData("01_standard_4_orders.csv", 4, "A → B → C → D", "B → D → C → A", "C → B → D → A", "D → B → C → A", "4,75")]
    [InlineData("02_dynamic_5_orders.csv", 5, "A → B → C → D → E", "A → C → B → D → E", "A → B → C → E → D", "A → C → B → E → D", "2,20")]
    public void Comparison_ShowsCompleteSmallSchedulesAndOneParityConfirmation(string file, int count,
        string fifo, string priority, string spt, string edd, string sptWait)
    {
        var result = Run("", "--compare", file);
        Assert.Equal(0, result.Code);
        Assert.Contains($"So sánh bốn chiến lược — {count} đơn · Binary Heap", result.Output);
        Assert.Equal(1, result.Output.Split("khớp cả lịch và chỉ số").Length - 1);
        var rows = TableRows(result.Output).Skip(count + 1).ToArray();
        Assert.Equal(new[] { "Chiến lược", "Thứ tự xử lý", "Chờ trung bình", "Trễ lớn nhất", "Tổng độ trễ", "Số đơn trễ hạn" }, rows[0]);
        Assert.Equal(new[] { "FIFO", "Priority", "SPT", "EDD" }, rows.Skip(1).Select(row => row[0]));
        Assert.Equal(new[] { fifo, priority, spt, edd }, rows.Skip(1).Select(row => row[1]));
        Assert.Equal(sptWait, rows[3][2]);
        Assert.DoesNotContain("...", result.Output);
    }

    [Fact]
    public void EmptyBatch_PreservesMessageAndSuccessfulExit()
    {
        string csv = Path.GetTempFileName();
        try
        {
            File.WriteAllText(csv, CsvOrderLoader.ExpectedHeader + "\n");
            var single = Run("", "--csv", csv, "priority", "compare");
            Assert.Equal(0, single.Code);
            Assert.Contains("Không có đơn hàng", single.Output);
            var comparison = Run("", "--compare", csv);
            Assert.Equal(0, comparison.Code);
            Assert.Contains("Không có đơn hàng", comparison.Output);
            Assert.Equal(1, comparison.Output.Split("khớp cả lịch và chỉ số").Length - 1);
        }
        finally { File.Delete(csv); }
    }

    [Fact]
    public void LongBatch_AbbreviatesSummaryOrderButKeepsEveryIndividualScheduleRow()
    {
        string csv = Path.GetTempFileName();
        try
        {
            File.WriteAllLines(csv, new[] { CsvOrderLoader.ExpectedHeader }
                .Concat(Enumerable.Range(1, 60).Select(i => $"JOB{i:000},2,0,1,1000,Desc,Channel")));
            var comparison = Run("", "--compare", csv);
            Assert.Equal(0, comparison.Code);
            var summaries = TableRows(comparison.Output).Where(row => row[0] is "FIFO" or "Priority" or "SPT" or "EDD").ToArray();
            Assert.Equal(4, summaries.Length);
            Assert.All(summaries, row => { Assert.StartsWith("JOB001 → JOB002", row[1]); Assert.EndsWith("...", row[1]); Assert.True(row[1].Length <= 48); });
            var single = Run("", "--csv", csv, "spt", "linear");
            Assert.Equal(0, single.Code);
            Assert.Contains("Lịch xử lý — SPT · Danh sách tuyến tính", single.Output);
            var schedule = TableRows(single.Output).Where(row => int.TryParse(row[0], out _)).ToArray();
            Assert.Equal(60, schedule.Length);
            Assert.Equal("JOB060", schedule[^1][1]);
        }
        finally { File.Delete(csv); }
    }

    private static string[][] TableRows(string output) => output.Split('\n')
        .Where(line => line.Contains(" | ")).Select(line => line.Split('|').Select(cell => cell.Trim()).ToArray()).ToArray();
}
