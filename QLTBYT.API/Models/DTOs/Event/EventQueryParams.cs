namespace QLTBYT.API.Models.DTOs.Event;

public class EventQueryParams
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int? StatusId { get; set; }
    public int? DeviceId { get; set; }
    public string? Search { get; set; }
    public string? DeviceCode { get; set; }
    public string? DeviceName { get; set; }
    public int? TypeId { get; set; }
    public string? Content { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}
