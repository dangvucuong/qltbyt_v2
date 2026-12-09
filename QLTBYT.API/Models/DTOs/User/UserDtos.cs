namespace QLTBYT.API.Models.DTOs.User;

public sealed record SigningProfileDto(string? SigningUserId, string? SigningSerialNumber);

public class UserListDto
{
    public int Id { get; set; }
    public string? Username { get; set; }
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public int? AccountType { get; set; }
    public string? Role { get; set; }
    public int? RoleId { get; set; }
    public string? RoleName { get; set; }
    public string? OrganizationIds { get; set; }
    public string? SigningUserId { get; set; }
    public string? SigningSerialNumber { get; set; }
}

public class CreateUserRequest
{
    public int? RoleId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public int AccountType { get; set; }
    public string? OrganizationIds { get; set; }
    public string? SigningUserId { get; set; }
    public string? SigningSerialNumber { get; set; }
}

public class UpdateUserRequest
{
    public int? RoleId { get; set; }
    public string? FullName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public int? AccountType { get; set; }
    public string? OrganizationIds { get; set; }
    public string? SigningUserId { get; set; }
    public string? SigningSerialNumber { get; set; }
    public string? NewPassword { get; set; }
}

