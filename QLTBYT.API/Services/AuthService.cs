using Microsoft.EntityFrameworkCore;
using QLTBYT.API.Authorization;
using QLTBYT.API.Data;
using QLTBYT.API.Helpers;
using QLTBYT.API.Models.DTOs.Auth;

namespace QLTBYT.API.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly JwtHelper _jwtHelper;
    private readonly DeviceAuthorization _authorization;

    public AuthService(AppDbContext context, JwtHelper jwtHelper, DeviceAuthorization authorization)
    {
        _context = context;
        _jwtHelper = jwtHelper;
        _authorization = authorization;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var username = request.Username?.Trim();
        var password = request.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return null;
        }

        var user = await _context.UserAccounts
            .Include(u => u.AssignedRole)
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user is null || string.IsNullOrEmpty(user.Password))
        {
            return null;
        }

        if (!PasswordHasher.Verify(password, user.Password))
        {
            return null;
        }

        // Nâng cấp plain-text / hash hỏng → BCrypt sau lần đăng nhập thành công.
        if (!PasswordHasher.IsBcryptHash(user.Password))
        {
            user.Password = PasswordHasher.Hash(password.Trim());
            await _context.SaveChangesAsync();
        }

        // Chuẩn hóa MaDV (dấu phẩy → chấm phẩy) khi đăng nhập.
        var normalizedMaDv = OrganizationScopeHelper.NormalizeOrganizationIds(user.OrganizationIds);
        if (!string.Equals(user.OrganizationIds, normalizedMaDv, StringComparison.Ordinal))
        {
            user.OrganizationIds = normalizedMaDv;
            await _context.SaveChangesAsync();
        }

        return new LoginResponse
        {
            Token = _jwtHelper.GenerateToken(user),
            User = await BuildUserInfoAsync(user)
        };
    }

    public async Task<bool> ChangePasswordAsync(int userId, ChangePasswordRequest request)
    {
        var user = await _context.UserAccounts.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null || string.IsNullOrEmpty(user.Password))
        {
            return false;
        }

        if (!PasswordHasher.Verify(request.CurrentPassword ?? string.Empty, user.Password))
        {
            return false;
        }

        var newPassword = (request.NewPassword ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(newPassword))
        {
            return false;
        }

        user.Password = PasswordHasher.Hash(newPassword);
        user.RegId = null;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<ForgotPasswordResponse?> ForgotPasswordAsync(ForgotPasswordRequest request, bool includeDevToken)
    {
        var user = await FindUserForForgotAsync(request);
        if (user is null)
        {
            return null;
        }

        var token = Guid.NewGuid().ToString("N")[..12];
        var expiry = DateTime.UtcNow.AddHours(1);
        user.RegId = $"RESET:{token}:{expiry:O}";
        await _context.SaveChangesAsync();

        return new ForgotPasswordResponse
        {
            Message = "Nếu tài khoản tồn tại, mã đặt lại mật khẩu đã được tạo (Development: xem ResetToken).",
            ResetToken = includeDevToken ? token : null
        };
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var user = await _context.UserAccounts.FirstOrDefaultAsync(u => u.Username == request.Username.Trim());
        if (user is null || string.IsNullOrWhiteSpace(user.RegId))
        {
            return false;
        }

        if (!TryParseResetToken(user.RegId, out var expectedToken, out var expiry))
        {
            return false;
        }

        if (!string.Equals(expectedToken, request.ResetToken.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (expiry < DateTime.UtcNow)
        {
            return false;
        }

        user.Password = PasswordHasher.Hash(request.NewPassword.Trim());
        user.RegId = null;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<UserInfoDto?> GetUserInfoAsync(int userId)
    {
        var user = await _context.UserAccounts.AsNoTracking().Include(u => u.AssignedRole)
            .FirstOrDefaultAsync(u => u.Id == userId);
        return user is null ? null : await BuildUserInfoAsync(user);
    }

    private async Task<UserInfoDto> BuildUserInfoAsync(Models.Domain.UserAccount user)
    {
        var info = RoleMapper.ToUserInfo(user);
        info.PermissionModeEnabled = _authorization.Enabled;
        if (user.AssignedRole is not { } role) return info;

        info.AssignedRole = new AssignedRoleDto(role.Id, role.Code, role.Name, role.IsActive);
        if (!role.IsActive) return info;
        if (role.IsSystem && role.Code == RoleAdministrationGuard.SystemAdminCode)
        {
            info.Permissions = PermissionCodes.All;
            return info;
        }

        var codes = await (from link in _context.RolePermissions
                           join permission in _context.Permissions on link.PermissionId equals permission.Id
                           where link.RoleId == role.Id
                           select permission.Code).ToListAsync();
        info.Permissions = codes.Where(code => !PermissionCodes.IsSystemAdminOnly(code)
                && PermissionCodes.All.Contains(code, StringComparer.Ordinal))
            .OrderBy(code => code, StringComparer.Ordinal).ToArray();
        return info;
    }

    private async Task<QLTBYT.API.Models.Domain.UserAccount?> FindUserForForgotAsync(ForgotPasswordRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.Username))
        {
            return await _context.UserAccounts.FirstOrDefaultAsync(u => u.Username == request.Username.Trim());
        }

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var email = request.Email.Trim();
            return await _context.UserAccounts.FirstOrDefaultAsync(u => u.Email == email);
        }

        return null;
    }

    private static bool TryParseResetToken(string regId, out string token, out DateTime expiry)
    {
        token = string.Empty;
        expiry = DateTime.MinValue;
        if (!regId.StartsWith("RESET:", StringComparison.Ordinal))
        {
            return false;
        }

        var parts = regId.Split(':', 3);
        if (parts.Length != 3)
        {
            return false;
        }

        token = parts[1];
        return DateTime.TryParse(parts[2], null, System.Globalization.DateTimeStyles.RoundtripKind, out expiry);
    }
}
