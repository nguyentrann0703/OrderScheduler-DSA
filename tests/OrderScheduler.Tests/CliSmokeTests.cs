using System.Diagnostics;
using System.Reflection;
using OrderScheduler.Core.IO;

namespace OrderScheduler.Tests;

public sealed class CliSmokeTests
{
    private static (int Code, string Output) Run(string input, params string[] arguments)
    {
        string root = Directory.GetParent(DatasetFilesTests.GetDataDirectory())!.FullName;
        string config = typeof(CliSmokeTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        string dll = Path.Combine(root, "src/OrderScheduler.App/bin", config, "net10.0/OrderScheduler.App.dll");
        var info = new ProcessStartInfo("dotnet") { WorkingDirectory = Path.GetTempPath(), RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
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
        Assert.Contains("khớp mọi dòng và chỉ số", result.Output);
        Assert.Equal(1, result.Output.Split("Tổng kết:").Length - 1);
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
                Assert.Contains("khớp mọi dòng và chỉ số", result.Output);
                Assert.Equal(1, result.Output.Split("Tổng kết:").Length - 1);
            }
            foreach (string pasted in new[] { $"\"{csv}", $"{csv}\"" })
            {
                var invalid = Run($"4\n{pasted}\n2\n3\n0\n");
                Assert.Contains("[LỖI]", invalid.Output);
                Assert.DoesNotContain("Tổng kết:", invalid.Output);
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
        Assert.Equal(8, menu.Output.Split("khớp mọi dòng và chỉ số").Length - 1);
        Assert.DoesNotContain("ms", menu.Output);
        Assert.Equal(0, Run("", "--compare", "01_standard_4_orders.csv").Code);
        Assert.Equal(0, Run("", "--help").Code);
    }
}
