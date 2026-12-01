using System.Text.RegularExpressions;

namespace QLTBYT.API.Helpers;

/// <summary>
/// Đổi câu lỗi model binding của ASP.NET (tiếng Anh) sang tiếng Việt trước khi trả cho giao diện.
/// Câu đã có dấu tiếng Việt, ví dụ FluentValidation, được giữ nguyên.
/// </summary>
public static partial class ModelStateMessage
{
    public static string ToVietnamese(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return "Dữ liệu không hợp lệ.";

        var text = message.Trim();
        if (text.Any(c => c > 127))
            return text;

        if (text.Contains("could not be converted", StringComparison.OrdinalIgnoreCase))
        {
            if (text.Contains("DateTime", StringComparison.OrdinalIgnoreCase)
                || text.Contains("DateOnly", StringComparison.OrdinalIgnoreCase))
                return "Ngày không đúng định dạng.";
            if (text.Contains("Boolean", StringComparison.OrdinalIgnoreCase))
                return "Giá trị đúng/sai không đúng định dạng.";
            if (NumberType().IsMatch(text))
                return "Số không đúng định dạng.";
            return "Giá trị không đúng định dạng.";
        }

        if (text.Contains("field is required", StringComparison.OrdinalIgnoreCase)
            || text.Contains("A non-empty request body is required", StringComparison.OrdinalIgnoreCase))
            return "Thiếu nội dung yêu cầu.";

        if (text.Contains("is not valid", StringComparison.OrdinalIgnoreCase))
            return "Giá trị không đúng định dạng.";

        return "Dữ liệu không hợp lệ.";
    }

    [GeneratedRegex(@"\b(Int16|Int32|Int64|Decimal|Double|Single|Float)\b", RegexOptions.IgnoreCase)]
    private static partial Regex NumberType();
}
