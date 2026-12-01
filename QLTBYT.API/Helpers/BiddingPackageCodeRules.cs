namespace QLTBYT.API.Helpers;

/// <summary>
/// Mã gói thầu là khóa liên kết thiết bị (Quanlythietbi.idGoithau).
/// So khớp không phân biệt hoa thường và bỏ khoảng trắng hai đầu.
/// </summary>
public static class BiddingPackageCodeRules
{
    public const string DuplicateMessage = "Mã gói thầu đã tồn tại.";

    public static bool IsSame(string? existing, string? incoming)
    {
        if (string.IsNullOrWhiteSpace(existing) || string.IsNullOrWhiteSpace(incoming))
            return false;

        return string.Equals(existing.Trim(), incoming.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
