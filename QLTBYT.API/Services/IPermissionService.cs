namespace QLTBYT.API.Services;

public interface IPermissionService
{
    Task<bool> HasPermissionAsync(int userId, string code, CancellationToken cancellationToken = default);
}
