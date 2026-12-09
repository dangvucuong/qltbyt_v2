using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLTBYT.API.Authorization;
using QLTBYT.API.Models.Common;
using QLTBYT.API.Models.DTOs.Warehouse;
using QLTBYT.API.Services;

namespace QLTBYT.API.Controllers;

[ApiController]
[Route("api/warehouse")]
public class WarehouseController : ControllerBase
{
    private readonly IWarehouseService _warehouse;

    public WarehouseController(IWarehouseService warehouse)
    {
        _warehouse = warehouse;
    }

    [HttpGet("commodities")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CommodityDto>>>> GetCommodities()
    {
        var list = await _warehouse.GetCommoditiesAsync();
        return Ok(ApiResponse<IReadOnlyList<CommodityDto>>.CreateSuccess(list));
    }

    [HttpPost("commodities/import")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseImportCatalog)]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> ImportExcel([FromForm] IFormFile? file)
    {
        if (file is null || file.Length == 0 ||
            !string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(ApiResponse<object>.CreateFail("Hãy chọn tệp Excel .xlsx có dữ liệu."));

        try
        {
            await using var stream = file.OpenReadStream();
            var imported = await _warehouse.ImportCommoditiesExcelAsync(stream);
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

    [HttpPost("commodities")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseManage)]
    public async Task<ActionResult<ApiResponse<CommodityDto>>> CreateCommodity([FromBody] CreateCommodityRequest request)
    {
        var item = await _warehouse.CreateCommodityAsync(request);
        return Ok(ApiResponse<CommodityDto>.CreateSuccess(item, "Thêm hàng hóa thành công."));
    }

    [HttpGet("batches")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BatchDto>>>> GetBatches()
    {
        var list = await _warehouse.GetBatchesAsync();
        return Ok(ApiResponse<IReadOnlyList<BatchDto>>.CreateSuccess(list));
    }

    [HttpPost("batches")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseManage)]
    public async Task<ActionResult<ApiResponse<BatchDto>>> CreateBatch([FromBody] CreateBatchRequest request)
    {
        var item = await _warehouse.CreateBatchAsync(request);
        return Ok(ApiResponse<BatchDto>.CreateSuccess(item, "Thêm lô hàng thành công."));
    }

    [HttpGet("imports")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockImportDto>>>> GetImports()
    {
        var list = await _warehouse.GetImportsAsync();
        return Ok(ApiResponse<IReadOnlyList<StockImportDto>>.CreateSuccess(list));
    }

    [HttpPost("imports")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseImportStock)]
    public async Task<ActionResult<ApiResponse<StockImportDto>>> Import([FromBody] CreateStockImportRequest request)
    {
        try
        {
            var item = await _warehouse.ImportStockAsync(request);
            return Ok(ApiResponse<StockImportDto>.CreateSuccess(item, "Nhập kho thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<StockImportDto>.CreateFail(ex.Message));
        }
    }

    [HttpGet("exports")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseRead)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StockExportDto>>>> GetExports()
    {
        var list = await _warehouse.GetExportsAsync();
        return Ok(ApiResponse<IReadOnlyList<StockExportDto>>.CreateSuccess(list));
    }

    [HttpPost("exports")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseExportStock)]
    public async Task<ActionResult<ApiResponse<StockExportDto>>> Export([FromBody] CreateStockExportRequest request)
    {
        try
        {
            var item = await _warehouse.ExportStockAsync(request);
            return Ok(ApiResponse<StockExportDto>.CreateSuccess(item, "Xuất kho thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<StockExportDto>.CreateFail(ex.Message));
        }
    }

    [HttpGet("report")]
    [Authorize(Policy = DeviceAuthorization.PolicyPrefix + PermissionCodes.WarehouseReportRead)]
    public async Task<ActionResult<ApiResponse<WarehouseReportDto>>> Report()
    {
        var data = await _warehouse.GetReportAsync();
        return Ok(ApiResponse<WarehouseReportDto>.CreateSuccess(data));
    }
}
