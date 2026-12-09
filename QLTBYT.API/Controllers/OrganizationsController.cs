using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLTBYT.API.Authorization;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.Organization;
using QLTBYT.API.Services;

namespace QLTBYT.API.Controllers;

[ApiController]
[Route("api/organizations")]
[ServiceFilter(typeof(DeviceOrganizationScopeFilter))]
public class OrganizationsController : ControllerBase
{
    private readonly IOrganizationService _organizationService;

    public OrganizationsController(IOrganizationService organizationService)
    {
        _organizationService = organizationService;
    }

    [HttpGet]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.OrganizationsRead)]
    public async Task<IActionResult> GetOrganizations()
    {
        var list = await _organizationService.GetOrganizationsAsync();
        return Ok(ApiResponse<List<OrganizationListDto>>.CreateSuccess(list));
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.OrganizationsRead)]
    public async Task<IActionResult> GetOrganization(int id)
    {
        var item = await _organizationService.GetOrganizationAsync(id);
        if (item is null)
            return NotFound(ApiResponse<OrganizationListDto>.CreateFail("Không tìm thấy đơn vị."));
        return Ok(ApiResponse<OrganizationListDto>.CreateSuccess(item));
    }

    [HttpPost]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.OrganizationsCreate)]
    public async Task<IActionResult> CreateOrganization([FromBody] CreateOrganizationRequest request)
    {
        try
        {
            var item = await _organizationService.CreateOrganizationAsync(request);
            return Ok(ApiResponse<OrganizationListDto>.CreateSuccess(item, "Thêm đơn vị thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<OrganizationListDto>.CreateFail(ex.Message));
        }
    }

    [HttpPost("import")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.OrganizationsImport)]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> ImportExcel([FromForm] IFormFile? file)
    {
        if (file is null || file.Length == 0 ||
            !string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(ApiResponse<object>.CreateFail("Hãy chọn tệp Excel .xlsx có dữ liệu."));

        try
        {
            await using var stream = file.OpenReadStream();
            var imported = await _organizationService.ImportExcelAsync(stream);
            return Ok(ApiResponse<object>.CreateSuccess(new { imported }));
        }
        catch (ExcelImportValidationException ex)
        {
            return BadRequest(new ApiResponse<ExcelImportReport> { Data = ex.Report, Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.CreateFail(ex.Message));
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.OrganizationsUpdate)]
    public async Task<IActionResult> UpdateOrganization(int id, [FromBody] UpdateOrganizationRequest request)
    {
        var item = await _organizationService.UpdateOrganizationAsync(id, request);
        if (item is null)
            return NotFound(ApiResponse<OrganizationListDto>.CreateFail("Không tìm thấy đơn vị."));
        return Ok(ApiResponse<OrganizationListDto>.CreateSuccess(item, "Cập nhật đơn vị thành công."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.OrganizationsDelete)]
    public async Task<IActionResult> DeleteOrganization(int id)
    {
        try
        {
            var ok = await _organizationService.DeleteOrganizationAsync(id);
            if (!ok)
                return NotFound(ApiResponse<object>.CreateFail("Không tìm thấy đơn vị."));
            return Ok(ApiResponse<object>.CreateSuccess(new { }, "Xóa đơn vị thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.CreateFail(ex.Message));
        }
    }
}
