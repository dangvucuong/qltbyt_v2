using ClosedXML.Excel;

namespace QLTBYT.API.Services;

internal static class CatalogExcel
{
    public static List<T> Read<T>(Stream stream, string[] headers, IEnumerable<string?> existingKeys,
        Func<ExcelImportRow, T> parse)
    {
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(stream);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
        {
            throw new ExcelImportValidationException(new(headers, new(),
                "Không đọc được tệp Excel. Hãy lưu tệp .xlsx theo mẫu rồi tải lại."));
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.First();
            var width = sheet.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
            var actualHeaders = Enumerable.Range(1, width).Select(i => sheet.Cell(1, i).GetString().Trim()).ToArray();
            var rows = sheet.RowsUsed().Where(row => row.RowNumber() > 1)
                .Where(row => row.CellsUsed().Any(cell => !string.IsNullOrWhiteSpace(cell.GetString())))
                .Select(row => new ExcelImportRow(row.RowNumber(),
                    Enumerable.Range(1, width).Select(i => row.Cell(i).GetFormattedString()).ToArray(), new())).ToList();
            var report = new ExcelImportReport(actualHeaders, rows);
            if (!actualHeaders.SequenceEqual(headers))
                throw new ExcelImportValidationException(report with
                    { FileError = "Tiêu đề cột không khớp. Chép dữ liệu vào tệp mẫu và giữ nguyên tiêu đề." });
            if (rows.Count == 0)
                throw new ExcelImportValidationException(report with
                    { FileError = "Tệp không có dữ liệu. Điền ít nhất một dòng dưới tiêu đề." });

            var existing = existingKeys.OfType<string>().Select(key => key.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var counts = rows.GroupBy(row => row.Values[0].Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
            var items = new List<T>(rows.Count);
            foreach (var row in rows)
            {
                var key = row.Values[0].Trim();
                if (key.Length > 0 && counts[key] > 1)
                    row.Issues.Add(new(headers[0], $"Giá trị «{key}» xuất hiện nhiều lần trong tệp.",
                        "Xóa dòng lặp hoặc dùng giá trị riêng cho từng bản ghi."));
                if (key.Length > 0 && existing.Contains(key))
                    row.Issues.Add(new(headers[0], $"Giá trị «{key}» đã tồn tại.",
                        "Bỏ dòng nếu bản ghi đã có hoặc dùng giá trị chưa được sử dụng."));
                items.Add(parse(row));
            }
            if (rows.Any(row => row.Issues.Count > 0))
                throw new ExcelImportValidationException(report);
            return items;
        }
    }

    public static string? Text(ExcelImportRow row, int column, string label, int maxLength = int.MaxValue, bool required = false)
    {
        var value = row.Values[column - 1].Trim();
        if (required && value.Length == 0)
            row.Issues.Add(new(label, "Thiếu dữ liệu bắt buộc.", $"Điền giá trị vào cột {label}."));
        if (value.Length > maxLength)
            row.Issues.Add(new(label, $"Giá trị dài hơn {maxLength} ký tự.", $"Rút ngắn còn tối đa {maxLength} ký tự."));
        return value.Length == 0 ? null : value;
    }

}
