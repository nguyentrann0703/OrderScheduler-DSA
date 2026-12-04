using System.Globalization;
using System.Text;
using OrderScheduler.Core.Models;

namespace OrderScheduler.Core.IO;

public static class CsvOrderLoader
{
    public const string ExpectedHeader = "OrderId,Priority,ArrivalTime,ProcessingTime,Deadline,Description,Channel";
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static List<Order> LoadFromFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Đường dẫn file CSV không được trống.", nameof(filePath));
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Không tìm thấy file CSV: {filePath}", filePath);

        return LoadFromText(File.ReadAllText(filePath, Encoding.UTF8));
    }

    public static List<Order> LoadFromText(string csvContent)
    {
        ArgumentNullException.ThrowIfNull(csvContent);
        if (csvContent.Length > 0 && csvContent[0] == '\uFEFF')
            csvContent = csvContent[1..]; // Bỏ UTF-8 BOM nếu có

        using var reader = new StringReader(csvContent);
        string? header = reader.ReadLine();
        if (header is null)
            throw new ArgumentException("File CSV rỗng, thiếu header.");
        if (!string.Equals(header.Trim(), ExpectedHeader, StringComparison.Ordinal))
            throw new ArgumentException($"Header CSV không đúng. Kỳ vọng: '{ExpectedHeader}', thực tế: '{header.Trim()}'.");

        var orders = new List<Order>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        int lineNum = 1;
        string? line;

        while ((line = reader.ReadLine()) is not null)
        {
            lineNum++;
            if (string.IsNullOrWhiteSpace(line)) continue;

            string[] cols = line.Split(',');
            if (cols.Length != 7)
                throw new ArgumentException($"Dòng {lineNum}: cần đúng 7 cột, đọc được {cols.Length} cột.");

            string orderId = cols[0].Trim();
            if (string.IsNullOrWhiteSpace(orderId))
                throw new ArgumentException($"Dòng {lineNum}: OrderId không được trống.");
            if (!seenIds.Add(orderId))
                throw new ArgumentException($"Dòng {lineNum}: OrderId '{orderId}' bị trùng.");

            int priority = ParseInt(cols[1], "Priority", lineNum);
            int arrival = ParseInt(cols[2], "ArrivalTime", lineNum);
            int processing = ParseInt(cols[3], "ProcessingTime", lineNum);
            int deadline = ParseInt(cols[4], "Deadline", lineNum);

            try
            {
                orders.Add(new Order(orderId, priority, arrival, processing, deadline, cols[5].Trim(), cols[6].Trim()));
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException($"Dòng {lineNum}: {ex.Message}", ex);
            }
        }

        return orders;
    }

    public static void SaveToFile(string filePath, IEnumerable<Order> orders)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Đường dẫn file CSV không được trống.", nameof(filePath));
        ArgumentNullException.ThrowIfNull(orders);

        string? dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var sb = new StringBuilder().AppendLine(ExpectedHeader);
        foreach (Order o in orders)
        {
            ArgumentNullException.ThrowIfNull(o);
            sb.AppendLine($"{o.OrderId},{o.Priority},{o.ArrivalTime},{o.ProcessingTime},{o.Deadline},{o.Description},{o.Channel}");
        }

        File.WriteAllText(filePath, sb.ToString(), Utf8NoBom);
    }

    private static int ParseInt(string raw, string field, int lineNum)
    {
        if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
            throw new ArgumentException($"Dòng {lineNum}: {field} ('{raw.Trim()}') không phải số nguyên hợp lệ.");
        return val;
    }
}
