using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Data;
using QLTBYT.API.Models.Domain;
using QLTBYT.API.Models.DTOs.Organization;

namespace QLTBYT.API.Services;

public partial class OrganizationService : IOrganizationService
{
    public async Task<int> ImportExcelAsync(Stream stream)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var types = await _context.OrganizationTypes.AsNoTracking().ToListAsync();
        var existing = await _context.Organizations.Select(item => item.Name).ToListAsync();
        var validator = new Validators.CreateOrganizationRequestValidator();
        var items = CatalogExcel.Read(stream,
            new[] { "Tên khoa phòng", "Loại đơn vị", "Điện thoại", "Email", "Địa chỉ", "Mã số thuế" }, existing, row =>
        {
            var type = CatalogExcel.Text(row, 2, "Loại đơn vị");
            var request = new CreateOrganizationRequest
            {
                Name = CatalogExcel.Text(row, 1, "Tên khoa phòng", 500, required: true) ?? "",
                Phone = CatalogExcel.Text(row, 3, "Điện thoại", 50),
                Email = CatalogExcel.Text(row, 4, "Email", 50),
                Address = CatalogExcel.Text(row, 5, "Địa chỉ"),
                TaxCode = CatalogExcel.Text(row, 6, "Mã số thuế", 50)
            };
            if (type != null)
            {
                var matches = types.Where(item => int.TryParse(type, out var id)
                    ? item.Id == id
                    : string.Equals(item.Name?.Trim(), type, StringComparison.OrdinalIgnoreCase)).ToList();
                if (matches.Count != 1)
                    row.Issues.Add(new("Loại đơn vị", $"«{type}» không khớp duy nhất với danh mục.",
                        "Điền tên chính xác hoặc ID loại đơn vị, hoặc để trống."));
                else
                    request.TypeId = matches[0].Id;
            }
            var validation = validator.Validate(request);
            if (!validation.IsValid)
                row.Issues.Add(new("Email", validation.Errors[0].ErrorMessage,
                    "Điền email hợp lệ, ví dụ khoa@example.com, hoặc để trống."));
            return NewOrganization(request);
        });
        _context.Organizations.AddRange(items);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return items.Count;
    }

    public async Task<OrganizationListDto?> GetOrganizationAsync(int id)
    {
        if (!IsOrganizationAllowed(id)) return null;

        var o = await _context.Organizations.AsNoTracking()
            .Include(x => x.OrganizationType)
            .FirstOrDefaultAsync(x => x.Id == id);
        return o is null ? null : Map(o);
    }

    public async Task<OrganizationListDto> CreateOrganizationAsync(CreateOrganizationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new InvalidOperationException("Tên đơn vị là bắt buộc.");

        var entity = NewOrganization(request);
        _context.Organizations.Add(entity);
        await _context.SaveChangesAsync();
        await _context.Entry(entity).Reference(e => e.OrganizationType).LoadAsync();
        return Map(entity);
    }

    public async Task<OrganizationListDto?> UpdateOrganizationAsync(int id, UpdateOrganizationRequest request)
    {
        if (!IsOrganizationAllowed(id)) return null;

        var entity = await _context.Organizations.FirstOrDefaultAsync(o => o.Id == id);
        if (entity is null) return null;
        if (request.Name is not null) entity.Name = request.Name.Trim();
        if (request.TypeId.HasValue) entity.TypeId = request.TypeId;
        if (request.Phone is not null) entity.Phone = request.Phone.Trim();
        if (request.Email is not null) entity.Email = request.Email.Trim();
        if (request.Address is not null) entity.Address = request.Address.Trim();
        if (request.TaxCode is not null) entity.TaxCode = request.TaxCode.Trim();
        await _context.SaveChangesAsync();
        await _context.Entry(entity).Reference(e => e.OrganizationType).LoadAsync();
        return Map(entity);
    }

    public async Task<bool> DeleteOrganizationAsync(int id)
    {
        if (!IsOrganizationAllowed(id)) return false;

        var hasDevices = await _context.Devices.AnyAsync(d => d.OrganizationId == id);
        if (hasDevices)
            throw new InvalidOperationException("Không xóa đơn vị còn thiết bị.");

        var entity = await _context.Organizations.FirstOrDefaultAsync(o => o.Id == id);
        if (entity is null) return false;
        _context.Organizations.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }

    private bool IsOrganizationAllowed(int id) =>
        !_currentUser.MustFilterByOrganization || _currentUser.OrganizationIds.Contains(id);

    private static Organization NewOrganization(CreateOrganizationRequest request) => new()
    {
        Name = request.Name.Trim(),
        TypeId = request.TypeId,
        Phone = request.Phone?.Trim(),
        Email = request.Email?.Trim(),
        Address = request.Address?.Trim(),
        TaxCode = request.TaxCode?.Trim()
    };

    private static OrganizationListDto Map(Organization o) => new()
    {
        Id = o.Id,
        Name = o.Name,
        TypeId = o.TypeId,
        TypeName = o.OrganizationType?.Name,
        Phone = o.Phone,
        Email = o.Email,
        Address = o.Address,
        TaxCode = o.TaxCode
    };
}
