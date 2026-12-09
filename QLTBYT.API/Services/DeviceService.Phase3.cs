using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Data;
using QLTBYT.API.Helpers;
using QLTBYT.API.Models.Domain;
using QLTBYT.API.Models.DTOs.Device;
using QLTBYT.API.Models.DTOs.Event;

namespace QLTBYT.API.Services;

public partial class DeviceService
{
    public async Task<DeviceDetailDto?> TransferDeviceAsync(int id, TransferDeviceRequest request)
    {
        var device = await _context.Devices.FirstOrDefaultAsync(d => d.Id == id);
        if (device is null || !IsDeviceAllowed(device))
            return null;

        if (!IsOrganizationAllowed(request.ToOrganizationId) ||
            (request.HandoverOrganizationId.HasValue && !IsOrganizationAllowed(request.HandoverOrganizationId)))
            return null;

        var fromOrg = device.OrganizationId;
        device.OrganizationId = request.ToOrganizationId;
        if (request.HandoverOrganizationId.HasValue)
            device.HandoverOrgId = request.HandoverOrganizationId;

        device.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var note = request.Note?.Trim() ?? "Chuyển giao thiết bị";
        await _deviceEventService.CreateForDeviceAsync(id, new CreateDeviceEventRequest
        {
            EventTypeId = 4,
            Content = $"{note} (tu DV {fromOrg} -> {request.ToOrganizationId})",
            Keyword = "Chuyển giao"
        }, statusId: 2, notifyCreated: false);

        await _audit.WriteAsync(_currentUser.UserId,
            $"Chuyển giao TB {DeviceIdentityHelper.DisplayCode(id, device.DeviceCode)}", id);
        return await GetDeviceByIdAsync(id);
    }

    public async Task<List<DeviceHistoryItemDto>> GetDeviceHistoryAsync(int id)
    {
        var device = await _context.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (device is null || !IsDeviceAllowed(device))
            return new List<DeviceHistoryItemDto>();

        var items = new List<DeviceHistoryItemDto>();
        var usageKeys = DeviceIdentityHelper.LookupKeys(id, device.DeviceCode);

        var events = await _context.DeviceEvents.AsNoTracking()
            .Where(e => e.DeviceId == id)
            .OrderByDescending(e => e.EventDateTime)
            .Take(50)
            .ToListAsync();
        items.AddRange(events.Select(e => new DeviceHistoryItemDto
        {
            Type = e.TypeId == 4 ? "Chuyển giao" : "Sự cố / yêu cầu",
            Content = string.IsNullOrWhiteSpace(e.ResolutionContent)
                ? e.Content
                : $"{e.Content} — Xử lý: {e.ResolutionContent}",
            Timestamp = e.EventDateTime,
            Actor = e.AccountUsername
        }));

        var usageRows = await _context.UsageLogs.AsNoTracking()
            .OrderByDescending(u => u.InputDate)
            .Take(2000)
            .ToListAsync();
        items.AddRange(usageRows
            .Where(u => u.DeviceCode != null && usageKeys.Contains(u.DeviceCode.Trim()))
            .Take(30)
            .Select(u => new DeviceHistoryItemDto
            {
                Type = "Nhật ký sử dụng",
                Content = $"Gio: {u.Hours}, Ca: {u.Sessions}",
                Timestamp = u.InputDate
            }));

        var audits = await _context.SystemAuditLogs.AsNoTracking()
            .Where(a => a.DeviceId == id)
            .OrderByDescending(a => a.Timestamp)
            .Take(30)
            .ToListAsync();
        items.AddRange(audits.Select(a => new DeviceHistoryItemDto
        {
            Type = "Audit",
            Content = a.Content,
            Timestamp = a.Timestamp
        }));

        return items.OrderByDescending(i => i.Timestamp).Take(80).ToList();
    }

    public async Task<DeviceDetailDto?> UpdateQrAsync(int id, UpdateDeviceQrRequest request)
    {
        var device = await _context.Devices.FirstOrDefaultAsync(d => d.Id == id);
        if (device is null || !IsDeviceAllowed(device))
            return null;

        var code = await _context.DeviceCodes.FirstOrDefaultAsync(c => c.DeviceId == id);
        if (code is null)
        {
            code = new DeviceCode { DeviceId = id };
            _context.DeviceCodes.Add(code);
        }
        if (request.QrCode is not null) code.QrCode = request.QrCode.Trim();
        if (request.Nfc is not null) code.Nfc = request.Nfc.Trim();
        await _context.SaveChangesAsync();
        return await GetDeviceByIdAsync(id);
    }

    public async Task<List<DeviceSupplyDto>> GetSuppliesAsync(int deviceId)
    {
        if (!await ApplyOrganizationScope(_context.Devices).AnyAsync(d => d.Id == deviceId))
            return new List<DeviceSupplyDto>();
        return await _context.DeviceSupplies.AsNoTracking()
            .Where(s => s.DeviceId == deviceId)
            .Select(s => new DeviceSupplyDto
            {
                Id = s.Id,
                Name = s.Name,
                Unit = s.Unit,
                Quantity = s.Quantity
            })
            .ToListAsync();
    }

    public async Task<DeviceSupplyDto> AddSupplyAsync(int deviceId, CreateDeviceSupplyRequest request)
    {
        var device = await _context.Devices.FirstOrDefaultAsync(d => d.Id == deviceId);
        if (device is null || !IsDeviceAllowed(device))
            throw new InvalidOperationException("Không tìm thấy thiết bị.");

        var entity = new DeviceSupply
        {
            DeviceId = deviceId,
            Name = request.Name.Trim(),
            Unit = request.Unit?.Trim(),
            Quantity = request.Quantity
        };
        _context.DeviceSupplies.Add(entity);
        await _context.SaveChangesAsync();
        return new DeviceSupplyDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Unit = entity.Unit,
            Quantity = entity.Quantity
        };
    }

    internal static readonly string[] SupplyExcelHeaders = { "Tên vật tư", "Đơn vị", "Số lượng" };

    public async Task<int> ImportSuppliesExcelAsync(int deviceId, Stream stream)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var device = await _context.Devices.FindAsync(deviceId);
        if (device is null || !IsDeviceAllowed(device))
            throw new InvalidOperationException("Không tìm thấy thiết bị.");

        var existingNames = await _context.DeviceSupplies.Where(s => s.DeviceId == deviceId)
            .Select(s => s.Name).ToListAsync();
        var items = CatalogExcel.Read(stream, SupplyExcelHeaders, existingNames, row =>
        {
            var quantityText = row.Values[2].Trim();
            int? quantity = null;
            if (quantityText.Length > 0)
            {
                if (int.TryParse(quantityText, out var parsed) && parsed >= 0)
                    quantity = parsed;
                else
                    row.Issues.Add(new(SupplyExcelHeaders[2], "Số lượng không hợp lệ.",
                        "Nhập số nguyên không âm, không dùng dấu phân cách hàng nghìn, hoặc để trống."));
            }
            return new DeviceSupply
            {
                DeviceId = deviceId,
                Name = CatalogExcel.Text(row, 1, SupplyExcelHeaders[0], 500, required: true),
                Unit = CatalogExcel.Text(row, 2, SupplyExcelHeaders[1], 100),
                Quantity = quantity
            };
        });
        _context.DeviceSupplies.AddRange(items);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return items.Count;
    }

    public async Task<bool> DeleteSupplyAsync(int deviceId, int supplyId)
    {
        if (!await ApplyOrganizationScope(_context.Devices).AnyAsync(d => d.Id == deviceId))
            return false;

        var entity = await _context.DeviceSupplies.FirstOrDefaultAsync(s => s.Id == supplyId && s.DeviceId == deviceId);
        if (entity is null) return false;
        _context.DeviceSupplies.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }

    private bool IsDeviceAllowed(Device device) => IsOrganizationAllowed(device.OrganizationId);

    private bool IsOrganizationAllowed(int? organizationId) =>
        !_currentUser.MustFilterByOrganization ||
        (organizationId.HasValue && _currentUser.OrganizationIds.Contains(organizationId.Value));
}
