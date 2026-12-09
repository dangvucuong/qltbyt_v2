using Microsoft.AspNetCore.Authorization;
using QLTBYT.API.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.UsageLog;
using QLTBYT.API.Services;

namespace QLTBYT.API.Controllers;

[ApiController]
[Route("api/usage-logs")]
[ServiceFilter(typeof(DeviceOrganizationScopeFilter))]
public class UsageLogsController : ControllerBase
{
    private readonly IUsageLogService _usageLogService;

    public UsageLogsController(IUsageLogService usageLogService)
    {
        _usageLogService = usageLogService;
    }

    [HttpGet]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.UsageLogsRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UsageLogDto>>>> GetLogs([FromQuery] UsageLogQueryParams query)
    {
        var list = await _usageLogService.GetLogsAsync(query);
        return Ok(ApiResponse<IReadOnlyList<UsageLogDto>>.CreateSuccess(list));
    }

    [HttpPost]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.UsageLogsCreate)]
    public async Task<ActionResult<ApiResponse<UsageLogDto>>> Create([FromBody] CreateUsageLogRequest request)
    {
        try
        {
            var item = await _usageLogService.UpsertAsync(request);
            return Ok(ApiResponse<UsageLogDto>.CreateSuccess(item, "Ghi nhật ký thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<UsageLogDto>.CreateFail(ex.Message));
        }
    }
}

