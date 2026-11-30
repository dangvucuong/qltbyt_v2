using System.Net;
using System.Text.Json;
using QLTBYT.API.Models.Common;

namespace QLTBYT.API.Middleware;

public class ErrorHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";

            var message = "Lỗi hệ thống. Vui lòng thử lại.";
            if (ex.Message.Contains("truncated", StringComparison.OrdinalIgnoreCase)
                || (ex.InnerException?.Message.Contains("truncated", StringComparison.OrdinalIgnoreCase) ?? false))
            {
                message = "Dữ liệu vượt quá độ dài cột database (thường Taikhoan.Matkhau). Chạy scripts/patch_matkhau_bcrypt.sql trên SQL Server.";
            }

            var payload = ApiResponse<object>.CreateFail(message);
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
        }
    }
}
