using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using QLTBYT.API.Data;

namespace QLTBYT.API.Infrastructure;

/// <summary>One-time fixes for legacy SQL schema (e.g. Taikhoan.Matkhau too short for BCrypt).</summary>
public static class LegacySchemaEnsurer
{
    /// <summary>BCrypt hashes need 60 characters; legacy column was nvarchar(50). COL_LENGTH returns bytes.</summary>
    private const int MinMatkhauColLengthBytes = 200;

    public static async Task EnsureMatkhauForBcryptAsync(
        AppDbContext context,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            const string alterSql =
                "IF COL_LENGTH('dbo.Taikhoan', 'Matkhau') IS NOT NULL " +
                "AND COL_LENGTH('dbo.Taikhoan', 'Matkhau') < {0} " +
                "BEGIN " +
                "  ALTER TABLE dbo.Taikhoan ALTER COLUMN Matkhau NVARCHAR(200) NULL; " +
                "END";

            await context.Database.ExecuteSqlRawAsync(alterSql, new object[] { MinMatkhauColLengthBytes }, cancellationToken);

            var length = await ReadMatkhauColLengthAsync(context, cancellationToken);
            if (length is null)
            {
                logger?.LogWarning("Không đọc được COL_LENGTH(Taikhoan.Matkhau).");
                return;
            }

            if (length < MinMatkhauColLengthBytes)
            {
                logger?.LogError(
                    "Taikhoan.Matkhau vẫn chỉ {Bytes} bytes (cần >= {Min}). " +
                    "Chạy scripts/patch_matkhau_bcrypt.sql trên SQL Server (cần quyền ALTER). " +
                    "Nếu không, tạo/đổi mật khẩu trên server sẽ thất bại.",
                    length, MinMatkhauColLengthBytes);
            }
            else
            {
                logger?.LogInformation("Taikhoan.Matkhau OK (COL_LENGTH={Bytes}).", length);
            }
        }
        catch (Exception ex)
        {
            logger?.LogError(
                ex,
                "Không ALTER được Taikhoan.Matkhau. Chạy scripts/patch_matkhau_bcrypt.sql trên DB server.");
        }
    }

    private static async Task<int?> ReadMatkhauColLengthAsync(AppDbContext context, CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await context.Database.OpenConnectionAsync(cancellationToken);
        }

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COL_LENGTH('dbo.Taikhoan', 'Matkhau')";
        var scalar = await cmd.ExecuteScalarAsync(cancellationToken);
        if (scalar is null or DBNull)
        {
            return null;
        }

        return Convert.ToInt32(scalar);
    }
}
