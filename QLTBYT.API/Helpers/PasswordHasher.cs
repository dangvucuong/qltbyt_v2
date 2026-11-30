namespace QLTBYT.API.Helpers;

public static class PasswordHasher
{
    public static string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password.Trim());

    public static bool Verify(string password, string storedHashOrPlain)
    {
        if (string.IsNullOrEmpty(storedHashOrPlain))
        {
            return false;
        }

        var input = password ?? string.Empty;
        // Không Trim mật khẩu plain cũ nếu DB lưu đúng khoảng trắng; chỉ trim khi so bcrypt / so sánh thông thường.
        var trimmed = input.Trim();

        if (IsBcryptHash(storedHashOrPlain))
        {
            try
            {
                // Thử đúng chuỗi gửi lên, rồi thử đã Trim (form/HTML hay thêm khoảng trắng).
                if (BCrypt.Net.BCrypt.Verify(input, storedHashOrPlain))
                {
                    return true;
                }

                return !string.Equals(input, trimmed, StringComparison.Ordinal)
                       && BCrypt.Net.BCrypt.Verify(trimmed, storedHashOrPlain);
            }
            catch (BCrypt.Net.SaltParseException)
            {
                // Hash bị cắt / hỏng (cột Matkhau quá ngắn trước đây) → coi như sai mật khẩu.
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        return storedHashOrPlain == input || storedHashOrPlain == trimmed;
    }

    public static bool IsBcryptHash(string? value) =>
        !string.IsNullOrEmpty(value) && value.StartsWith("$2", StringComparison.Ordinal);
}
