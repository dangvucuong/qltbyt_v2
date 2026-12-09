using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Authorization;
using QLTBYT.API.Data;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.Domain;
using QLTBYT.API.Services;
using System.ComponentModel.DataAnnotations;

namespace QLTBYT.API.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize(Policy = PermissionRequirement.PolicyPrefix + PermissionCodes.RolesRead)]
public sealed class RolesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICurrentUserService _actor;

    public RolesController(AppDbContext db, ICurrentUserService actor)
    {
        _db = db;
        _actor = actor;
    }

    [HttpGet]
    public async Task<IActionResult> List() => Success(await _db.Roles.AsNoTracking()
        .OrderBy(r => r.Name)
        .Select(r => new { r.Id, r.Code, r.Name, r.Description, r.IsActive, r.IsSystem,
            AccountCount = _db.UserAccounts.Count(u => u.RoleId == r.Id) }).ToListAsync());

    [HttpGet("/api/permissions")]
    public async Task<IActionResult> Permissions() => Success(await _db.Permissions.AsNoTracking()
        .OrderBy(p => p.Group).ThenBy(p => p.Code).ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var role = await _db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (role is null) return NotFound();
        var permissionCodes = role.Code == RoleAdministrationGuard.SystemAdminCode && role.IsSystem
            ? PermissionCodes.All
            : await (from link in _db.RolePermissions
                     join permission in _db.Permissions on link.PermissionId equals permission.Id
                     where link.RoleId == id
                     orderby permission.Code
                     select permission.Code).ToListAsync();
        return Success(new { role.Id, role.Code, role.Name, role.Description, role.IsActive,
            role.IsSystem, PermissionCodes = permissionCodes });
    }

    [HttpPost]
    [Authorize(Policy = PermissionRequirement.PolicyPrefix + PermissionCodes.RolesManage)]
    public Task<IActionResult> Create(CreateRoleRequest request) =>
        Save(null, request.Code, request.Name, request.Description, request.PermissionCodes);

    [HttpPut("{id:int}")]
    [HttpPost("{id:int}/update")]
    [Authorize(Policy = PermissionRequirement.PolicyPrefix + PermissionCodes.RolesManage)]
    public Task<IActionResult> Update(int id, UpdateRoleRequest request) =>
        Save(id, null, request.Name, request.Description, request.PermissionCodes);

    private async Task<IActionResult> Save(
        int? id, string? code, string name, string? description, string[] codes)
    {
        if (string.IsNullOrWhiteSpace(name) || codes is null ||
            codes.Any(c => !PermissionCodes.All.Contains(c, StringComparer.Ordinal) ||
                PermissionCodes.IsSystemAdminOnly(c)))
            return Failure("Tên vai trò hoặc danh sách quyền không hợp lệ.");

        await using var transaction = await RoleAdministrationGuard.LockAsync(_db);
        if (!await RoleAdministrationGuard.IsSystemAdminAsync(_db, _actor.UserId)) return Forbid();
        Role role;
        if (id.HasValue)
        {
            var existing = await _db.Roles.FindAsync(id.Value);
            if (existing is null) return NotFound();
            if (existing.IsSystem && existing.Code == RoleAdministrationGuard.SystemAdminCode)
                return Failure("Không thể sửa vai trò quản trị hệ thống.");
            role = existing;
        }
        else
        {
            code = code?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code) || await _db.Roles.AnyAsync(r => r.Code == code))
                return Failure("Mã vai trò trống hoặc đã tồn tại.");
            role = new Role { Code = code };
            _db.Roles.Add(role);
        }

        var wanted = codes.ToHashSet(StringComparer.Ordinal);
        // Resolve against the catalog without generating an oversized SQL IN list.
        var catalog = await _db.Permissions.AsNoTracking().ToListAsync();
        var selected = catalog.Where(p => wanted.Contains(p.Code)).ToList();
        if (selected.Count != wanted.Count) return Failure("Danh mục quyền chưa được nạp đầy đủ.");
        var previous = id.HasValue
            ? await _db.RolePermissions.Where(r => r.RoleId == id.Value).ToListAsync()
            : new List<RolePermission>();
        var beforeName = id.HasValue ? role.Name : null;
        var beforeDescription = role.Description;
        role.Name = name.Trim();
        role.Description = description?.Trim();
        await _db.SaveChangesAsync();
        var previousIds = previous.Select(p => p.PermissionId).ToHashSet();
        var selectedIds = selected.Select(p => p.Id).ToHashSet();
        _db.RolePermissions.RemoveRange(previous.Where(p => !selectedIds.Contains(p.PermissionId)));
        _db.RolePermissions.AddRange(selected.Where(p => !previousIds.Contains(p.Id))
            .Select(p => new RolePermission { RoleId = role.Id, PermissionId = p.Id }));
        var before = string.Join(", ", catalog.Where(p => previousIds.Contains(p.Id)).Select(p => p.Code).OrderBy(c => c));
        var after = string.Join(", ", wanted.OrderBy(c => c));
        RoleAdministrationGuard.Audit(_db, _actor.UserId,
            $"Vai trò {role.Code}: tên [{beforeName}] → [{role.Name}], mô tả [{beforeDescription}] → [{role.Description}], quyền [{before}] → [{after}].");
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Success(new { role.Id, role.Code, role.Name, role.Description, role.IsActive,
            role.IsSystem, PermissionCodes = wanted.OrderBy(c => c).ToArray() });
    }

    [HttpPatch("{id:int}/status")]
    [HttpPost("{id:int}/status")]
    [Authorize(Policy = PermissionRequirement.PolicyPrefix + PermissionCodes.RolesManage)]
    public Task<IActionResult> SetStatus(int id, RoleStatusRequest request) => ChangeStatus(id, request.IsActive);

    [HttpDelete("{id:int}")]
    [HttpPost("{id:int}/delete")]
    [Authorize(Policy = PermissionRequirement.PolicyPrefix + PermissionCodes.RolesManage)]
    public Task<IActionResult> Delete(int id) => ChangeStatus(id, null);

    private async Task<IActionResult> ChangeStatus(int id, bool? active)
    {
        await using var transaction = await RoleAdministrationGuard.LockAsync(_db);
        if (!await RoleAdministrationGuard.IsSystemAdminAsync(_db, _actor.UserId)) return Forbid();
        var role = await _db.Roles.FindAsync(id);
        if (role is null) return NotFound();
        if ((role.IsSystem && (!active.HasValue || role.Code == RoleAdministrationGuard.SystemAdminCode)) ||
            (active != true && await _db.UserAccounts.AnyAsync(u => u.RoleId == id)))
            return Failure("Không thể xóa hoặc vô hiệu hóa vai trò này.");

        var before = role.IsActive;
        if (active.HasValue)
            role.IsActive = active.Value;
        else
        {
            _db.RolePermissions.RemoveRange(await _db.RolePermissions.Where(p => p.RoleId == id).ToListAsync());
            _db.Roles.Remove(role);
        }
        RoleAdministrationGuard.Audit(_db, _actor.UserId,
            $"Vai trò {role.Code}: trạng thái [{before}] → [{active?.ToString() ?? "Đã xóa"}].");
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Success(new { Id = id, IsActive = active });
    }

    private IActionResult Success(object data) => Ok(ApiResponse<object>.CreateSuccess(data));
    private IActionResult Failure(string message) => BadRequest(ApiResponse<object>.CreateFail(message));
}

public record CreateRoleRequest(
    [Required, RegularExpression("[A-Za-z0-9_]{1,100}")] string Code,
    [Required, MaxLength(200)] string Name,
    [MaxLength(500)] string? Description,
    [Required] string[] PermissionCodes);

public record UpdateRoleRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(500)] string? Description,
    [Required] string[] PermissionCodes);

public record RoleStatusRequest([property: System.Text.Json.Serialization.JsonRequired] bool IsActive);
