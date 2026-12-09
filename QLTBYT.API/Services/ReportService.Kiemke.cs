using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Authorization;
using QLTBYT.API.Helpers;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.Report;
using QLTBYT.API.Models.Domain;

namespace QLTBYT.API.Services;

public partial class ReportService
{
    public async Task<PagedResult<KiemkeAssetRowDto>> GetKiemkeAssetsAsync(KiemkeAssetQueryParams query)
    {
        var includeFinancial = !_authorization.Enabled || await CanReadInventoryFinancialAsync();
        var rows = await BuildKiemkeAssetRowsAsync(query, includeFinancial);
        return Paginate(rows, query.Page, query.PageSize);
    }

    public async Task<byte[]> ExportKiemkeAssetsExcelAsync(KiemkeAssetQueryParams query)
    {
        var includeFinancial = await CanReadInventoryFinancialAsync();
        var rows = await BuildKiemkeAssetRowsAsync(query, !_authorization.Enabled || includeFinancial);
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Kiểm kê TBYT");
        var headers = new List<string>
        {
            "Tên TB", "Mã tài sản", "Hãng SX", "Model", "Serial", "Số lượng", "ĐVT", "Khoa phòng"
        };
        if (includeFinancial)
        {
            headers.Add("Nguyên giá");
            headers.Add("Vị trí");
            headers.Add("Nguồn mua sắm");
            headers.Add("Ngày tiếp nhận");
            headers.Add("Khấu hao");
        }
        headers.Add("Ghi chú");
        for (var column = 0; column < headers.Count; column++)
            sheet.Cell(1, column + 1).Value = headers[column];

        var r = 2;
        foreach (var row in rows)
        {
            var column = 1;
            sheet.Cell(r, column++).Value = row.Name;
            sheet.Cell(r, column++).Value = row.IdentityCode;
            sheet.Cell(r, column++).Value = row.Manufacturer;
            sheet.Cell(r, column++).Value = row.ModelCode;
            sheet.Cell(r, column++).Value = row.Serial;
            sheet.Cell(r, column++).Value = row.Quantity;
            sheet.Cell(r, column++).Value = row.Unit;
            sheet.Cell(r, column++).Value = row.OrganizationName;
            if (includeFinancial)
            {
                sheet.Cell(r, column++).Value = row.TotalAmount;
                sheet.Cell(r, column++).Value = row.LocationCode;
                sheet.Cell(r, column++).Value = row.ProcurementSourceLabel;
                sheet.Cell(r, column++).Value = row.ReceivedDate?.ToString("dd/MM/yyyy");
                sheet.Cell(r, column++).Value = row.DepreciationAmount;
            }
            sheet.Cell(r, column).Value = row.Note;
            r++;
        }

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private Task<bool> CanReadInventoryFinancialAsync()
    {
        if (!_authorization.Enabled)
            return Task.FromResult(_currentUser.Role is "Admin" or "Technician");

        return _currentUser.UserId is int userId
            ? _permissions.HasPermissionAsync(userId, PermissionCodes.InventoryReadFinancial)
            : Task.FromResult(false);
    }

    private async Task<List<KiemkeAssetRowDto>> BuildKiemkeAssetRowsAsync(
        KiemkeAssetQueryParams query, bool includeFinancial)
    {
        IQueryable<Device> queryable = ScopedDevices()
            .Include(d => d.Organization)
            .Where(d => d.TotalAmount != null && d.TotalAmount.Trim() != string.Empty);

        if (query.OrganizationId is > 0)
            queryable = queryable.Where(d => d.OrganizationId == query.OrganizationId);

        var procurement = NormalizeOptionalFilter(query.ProcurementSource);
        if (includeFinancial && !string.IsNullOrEmpty(procurement))
            queryable = queryable.Where(d => d.ProcurementSource == procurement);

        if (includeFinancial && query.ReceivedYear is > 1900)
            queryable = queryable.Where(d => d.ReceivedDate != null && d.ReceivedDate.Value.Year == query.ReceivedYear);

        if (includeFinancial)
            queryable = ApplyLocationFilter(queryable, NormalizeOptionalFilter(query.LocationCode));

        var devices = await queryable.OrderBy(d => d.Name).ToListAsync();

        IEnumerable<Device> filtered = devices;
        if (includeFinancial && query.ExcludeZeroAmount)
            filtered = filtered.Where(BaocaoHelper.HasAssetValue);

        if (includeFinancial && query.MinAmount is > 0)
            filtered = filtered.Where(d => FinancialParseHelper.ParseLegacyAmount(d.TotalAmount) >= query.MinAmount.Value);

        if (includeFinancial && query.MaxAmount.HasValue)
            filtered = filtered.Where(d => FinancialParseHelper.ParseLegacyAmount(d.TotalAmount) <= query.MaxAmount.Value);

        return filtered.Select(device => MapKiemkeRow(device, includeFinancial)).ToList();
    }

    private static string? NormalizeOptionalFilter(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        if (string.Equals(trimmed, "null", StringComparison.OrdinalIgnoreCase)) return null;
        return trimmed;
    }

    private static KiemkeAssetRowDto MapKiemkeRow(Device device, bool includeFinancial)
    {
        var amount = includeFinancial ? FinancialParseHelper.ParseLegacyAmount(device.TotalAmount) : (double?)null;
        return new KiemkeAssetRowDto
        {
            Id = device.Id,
            Name = device.Name,
            IdentityCode = device.IdentityCode,
            Manufacturer = device.Manufacturer,
            ModelCode = device.ModelCode,
            Serial = device.Serial,
            Quantity = device.Quantity,
            Unit = device.Unit,
            OrganizationName = device.Organization?.Name,
            LocationCode = includeFinancial ? device.LocationCode : null,
            ProcurementSourceLabel = includeFinancial ? BaocaoHelper.ResolveProcurementLabel(device.ProcurementSource) : null,
            TotalAmount = amount,
            ReceivedDate = includeFinancial ? device.ReceivedDate : null,
            DepreciationAmount = amount is double value ? BaocaoHelper.CalculateDepreciation(value, device.ReceivedDate) : null,
            Note = device.Note
        };
    }
}
