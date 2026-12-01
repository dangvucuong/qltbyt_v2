namespace QLTBYT.API.Helpers;

/// <summary>
/// Gộp Số giờ / Số ca khi ghi nhật ký.
/// Giá trị null nghĩa là client không gửi trường đó.
/// </summary>
public static class UsageLogMerge
{
    public const string RequireValueMessage = "Nhập ít nhất Số giờ hoặc Số ca.";

    public readonly record struct Result(int? Hours, int? Sessions);

    /// <summary>
    /// Bản ghi mới lưu đúng giá trị được gửi (trường trống giữ null).
    /// Bản ghi đã có: trường trống giữ số liệu cũ; trường có số (kể cả 0) thì cập nhật.
    /// Cả hai trống thì từ chối, không ghi.
    /// </summary>
    public static Result Apply(int? currentHours, int? currentSessions, int? hours, int? sessions, bool isNew)
    {
        if (hours is null && sessions is null)
            throw new InvalidOperationException(RequireValueMessage);

        if (isNew)
            return new Result(hours, sessions);

        return new Result(hours ?? currentHours, sessions ?? currentSessions);
    }
}
