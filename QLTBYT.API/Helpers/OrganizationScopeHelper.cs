namespace QLTBYT.API.Helpers;

public static class OrganizationScopeHelper
{
    private static readonly char[] Separators = { ';', ',' };

    /// <summary>
    /// Parse MaDV legacy: hỗ trợ cả ';' và ',' (dữ liệu cũ hay dùng cả hai).
    /// </summary>
    public static List<int> ParseOrganizationIds(string? maDv)
    {
        if (string.IsNullOrWhiteSpace(maDv))
        {
            return new List<int>();
        }

        return maDv.Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();
    }

    /// <summary>Chuẩn hóa MaDV về dạng "1;2;3" (bỏ khoảng trắng, đổi dấu phẩy).</summary>
    public static string? NormalizeOrganizationIds(string? maDv)
    {
        if (maDv is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(maDv))
        {
            return string.Empty;
        }

        var ids = ParseOrganizationIds(maDv);
        return ids.Count == 0 ? string.Empty : string.Join(';', ids);
    }

    public static bool IsOrganizationAllowed(int? organizationId, IReadOnlyList<int> allowedIds)
    {
        if (organizationId is null)
        {
            return false;
        }

        return allowedIds.Contains(organizationId.Value);
    }
}
