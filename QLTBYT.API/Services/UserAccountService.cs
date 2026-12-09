using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Data;
using QLTBYT.API.Helpers;
using QLTBYT.API.Models.Domain;
using QLTBYT.API.Models.DTOs.User;

namespace QLTBYT.API.Services;

public interface IUserAccountService
{
    Task<SigningProfileDto?> GetSigningProfileAsync(int id);
    Task<SigningProfileDto?> SaveSigningProfileAsync(int id, SigningProfileDto request);
    Task<List<UserListDto>> GetUsersAsync();
    Task<UserListDto?> GetUserAsync(int id);
    Task<UserListDto> CreateUserAsync(CreateUserRequest request);
    Task<UserListDto?> UpdateUserAsync(int id, UpdateUserRequest request);
    Task<bool> DeleteUserAsync(int id);
}

public class UserAccountService : IUserAccountService
{
    private const int MinPasswordLength = 6;

    private readonly AppDbContext _context;
    private readonly ISystemAuditService _audit;
    private readonly ICurrentUserService _currentUser;

    public UserAccountService(AppDbContext context, ISystemAuditService audit, ICurrentUserService currentUser)
    {
        _context = context;
        _audit = audit;
        _currentUser = currentUser;
    }

    public async Task<List<UserListDto>> GetUsersAsync()
    {
        return await _context.UserAccounts
            .AsNoTracking()
            .Include(u => u.AssignedRole)
            .OrderBy(u => u.Username)
            .Select(u => Map(u))
            .ToListAsync();
    }

    public async Task<UserListDto?> GetUserAsync(int id)
    {
        var u = await _context.UserAccounts.AsNoTracking().Include(x => x.AssignedRole)
            .FirstOrDefaultAsync(x => x.Id == id);
        return u is null ? null : Map(u);
    }

    public Task<SigningProfileDto?> GetSigningProfileAsync(int id) =>
        _context.UserAccounts.AsNoTracking().Where(user => user.Id == id)
            .Select(user => new SigningProfileDto(user.SigningUserId, user.SigningSerialNumber))
            .FirstOrDefaultAsync();

    public async Task<SigningProfileDto?> SaveSigningProfileAsync(int id, SigningProfileDto request)
    {
        var signing = NormalizeSigningAccount(request.SigningUserId, request.SigningSerialNumber);
        var user = await _context.UserAccounts.FirstOrDefaultAsync(account => account.Id == id);
        if (user is null) return null;

        user.SigningUserId = signing?.UserId;
        user.SigningSerialNumber = signing?.SerialNumber;
        await SaveUserChangesAsync();
        await _audit.WriteAsync(id, "Cập nhật thông tin ký số cá nhân");
        return new SigningProfileDto(user.SigningUserId, user.SigningSerialNumber);
    }

    public async Task<UserListDto> CreateUserAsync(CreateUserRequest request)
    {
        var username = request.Username?.Trim() ?? string.Empty;
        var password = request.Password?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Tên đăng nhập và mật khẩu là bắt buộc.");

        if (password.Length < MinPasswordLength)
            throw new InvalidOperationException($"Mật khẩu phải có ít nhất {MinPasswordLength} ký tự.");

        await using var transaction = await LockAccountAdministrationAsync();
        var assignedRole = await FindActiveRoleAsync(request.RoleId);
        var exists = await _context.UserAccounts.AnyAsync(u => u.Username == username);
        if (exists)
            throw new InvalidOperationException("Tên đăng nhập đã tồn tại.");

        var signing = NormalizeSigningAccount(request.SigningUserId, request.SigningSerialNumber);
        var entity = new UserAccount
        {
            Username = username,
            Password = PasswordHasher.Hash(password),
            FullName = request.FullName?.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            AccountType = request.AccountType,
            RoleId = request.RoleId,
            AssignedRole = assignedRole,
            OrganizationIds = OrganizationScopeHelper.NormalizeOrganizationIds(request.OrganizationIds),
            SigningUserId = signing?.UserId,
            SigningSerialNumber = signing?.SerialNumber,
            Admin = request.AccountType == 0 ? 1 : 0
        };
        _context.UserAccounts.Add(entity);
        await SaveUserChangesAsync();
        if (entity.RoleId.HasValue)
        {
            RoleAdministrationGuard.Audit(_context, _currentUser.UserId,
                $"Tài khoản ID={entity.Id}: vai trò [trống] → [{entity.RoleId}].");
            await SaveUserChangesAsync();
        }
        await transaction.CommitAsync();
        await _audit.WriteAsync(_currentUser.UserId, $"Tạo tài khoản {entity.Username}");
        return Map(entity);
    }

    public async Task<UserListDto?> UpdateUserAsync(int id, UpdateUserRequest request)
    {
        await using var transaction = await LockAccountAdministrationAsync();
        var entity = await _context.UserAccounts.Include(u => u.AssignedRole)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (entity is null)
            return null;

        if (request.SigningUserId is not null || request.SigningSerialNumber is not null)
        {
            var signing = NormalizeSigningAccount(request.SigningUserId ?? entity.SigningUserId,
                request.SigningSerialNumber ?? entity.SigningSerialNumber);
            entity.SigningUserId = signing?.UserId;
            entity.SigningSerialNumber = signing?.SerialNumber;
        }

        if (request.FullName is not null)
            entity.FullName = request.FullName.Trim();
        if (request.Phone is not null)
            entity.Phone = request.Phone.Trim();
        if (request.Email is not null)
            entity.Email = request.Email.Trim();
        if (request.AccountType.HasValue)
        {
            entity.AccountType = request.AccountType.Value;
            entity.Admin = request.AccountType.Value == 0 ? 1 : 0;
        }
        if (request.OrganizationIds is not null)
            entity.OrganizationIds = OrganizationScopeHelper.NormalizeOrganizationIds(request.OrganizationIds);

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            var newPassword = request.NewPassword.Trim();
            if (newPassword.Length < MinPasswordLength)
                throw new InvalidOperationException($"Mật khẩu mới phải có ít nhất {MinPasswordLength} ký tự.");

            entity.Password = PasswordHasher.Hash(newPassword);
            entity.RegId = null;
        }

        if (request.RoleId.HasValue && entity.RoleId != request.RoleId)
        {
            var assignedRole = await FindActiveRoleAsync(request.RoleId);
            await RoleAdministrationGuard.EnsureCanRemoveAdminAsync(_context, id);
            RoleAdministrationGuard.Audit(_context, _currentUser.UserId,
                $"Tài khoản ID={id}: vai trò [{entity.RoleId}] → [{request.RoleId}].");
            entity.RoleId = request.RoleId;
            entity.AssignedRole = assignedRole;
        }

        await SaveUserChangesAsync();
        await transaction.CommitAsync();
        await _audit.WriteAsync(_currentUser.UserId, $"Cập nhật tài khoản ID={id}");
        return Map(entity);
    }

    public async Task<bool> DeleteUserAsync(int id)
    {
        if (_currentUser.UserId == id)
            throw new InvalidOperationException("Không thể xóa tài khoản đang đăng nhập.");

        await using var transaction = await LockAccountAdministrationAsync();
        var entity = await _context.UserAccounts.FirstOrDefaultAsync(u => u.Id == id);
        if (entity is null)
            return false;

        await RoleAdministrationGuard.EnsureCanRemoveAdminAsync(_context, id);
        _context.UserAccounts.Remove(entity);
        await SaveUserChangesAsync();
        await transaction.CommitAsync();
        await _audit.WriteAsync(_currentUser.UserId, $"Xóa tài khoản ID={id}");
        return true;
    }

    private async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> LockAccountAdministrationAsync()
    {
        var transaction = await RoleAdministrationGuard.LockAsync(_context);
        try
        {
            if (!await RoleAdministrationGuard.IsSystemAdminAsync(_context, _currentUser.UserId))
                throw new UnauthorizedAccessException("Chỉ quản trị hệ thống được quản trị tài khoản.");
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    private async Task<Role?> FindActiveRoleAsync(int? roleId)
    {
        if (!roleId.HasValue) return null;
        return await _context.Roles.FirstOrDefaultAsync(r => r.Id == roleId.Value && r.IsActive)
            ?? throw new InvalidOperationException("Vai trò không tồn tại hoặc đã bị vô hiệu hóa.");
    }

    private async Task SaveUserChangesAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsStringTruncation(ex))
        {
            throw new InvalidOperationException(
                "Lưu thất bại do cột database quá ngắn (thường là Taikhoan.Matkhau). " +
                "Chạy scripts/patch_matkhau_bcrypt.sql trên SQL Server rồi thử lại.");
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException(
                "Không lưu được tài khoản trên database. Kiểm tra kết nối SQL và quyền ghi bảng Taikhoan.",
                ex);
        }
    }

    private static bool IsStringTruncation(DbUpdateException ex)
    {
        for (Exception? e = ex; e != null; e = e.InnerException)
        {
            if (e is SqlException sql)
            {
                // 8152 = String or binary data would be truncated
                if (sql.Number == 8152) return true;
                if (sql.Message.Contains("truncated", StringComparison.OrdinalIgnoreCase)) return true;
            }

            if (e.Message.Contains("truncated", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static SigningAccount? NormalizeSigningAccount(string? userId, string? serial)
    {
        userId = userId?.Trim();
        serial = serial?.Trim();
        if (string.IsNullOrEmpty(userId) && string.IsNullOrEmpty(serial)) return null;
        if (string.IsNullOrEmpty(userId) || userId.Length > 128 || string.IsNullOrEmpty(serial))
            throw new InvalidOperationException("Hãy nhập cả User ID CA2 RS và serial chứng thư. User ID tối đa 128 ký tự.");
        var normalized = new string(serial.Where(c => !char.IsWhiteSpace(c) && c != '-' && c != ':').ToArray());
        if (normalized.Length is < 1 or > 128 || normalized.Any(c => !Uri.IsHexDigit(c)))
            throw new InvalidOperationException("Serial chứng thư phải là mã hexadecimal hợp lệ.");
        return new SigningAccount(userId, normalized.ToUpperInvariant());
    }

    private static UserListDto Map(UserAccount u) => new()
    {
        RoleId = u.RoleId,
        RoleName = u.AssignedRole?.Name,
        Id = u.Id,
        Username = u.Username,
        FullName = u.FullName,
        Phone = u.Phone,
        Email = u.Email,
        AccountType = u.AccountType,
        Role = RoleMapper.ResolveRole(u),
        SigningUserId = u.SigningUserId,
        SigningSerialNumber = u.SigningSerialNumber,
        OrganizationIds = u.OrganizationIds
    };
}
