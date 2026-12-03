namespace QLTBYT.API.Models.DTOs.Device;

public class UpdateDeviceRequest
{
    public string Name { get; set; } = string.Empty;
    public int TypeId { get; set; }
    public int OrganizationId { get; set; }
    public int StatusId { get; set; }
    public string? IdentityCode { get; set; }
    public string? ModelCode { get; set; }
    public string? Serial { get; set; }
    public string? Manufacturer { get; set; }
    public string? CountryOfOrigin { get; set; }
    public string? YearOfManufacture { get; set; }
    public string? TechnicalSpecs { get; set; }
    public string? ConditionNote { get; set; }
    public string? DeviceGroup { get; set; }
    public string? Classification { get; set; }
    public int? HandoverOrgId { get; set; }
    public int? MaintenanceOrgId { get; set; }
    public string? BiddingPackageCode { get; set; }
    public double? Quantity { get; set; }
    public string? Unit { get; set; }
    public string? UnitPrice { get; set; }
    public string? TotalAmount { get; set; }
    public string? LocationCode { get; set; }
    public string? ProcurementSource { get; set; }
    public string? WarrantyDueMarker { get; set; }
    public string? MaintenanceDueMarker { get; set; }
    public string? CalibrationDueMarker { get; set; }
    public string? InspectionDueMarker { get; set; }
    public string? PutIntoUseMarker { get; set; }
    public string? SpecializedName { get; set; }
    public DateTime? ReceivedDate { get; set; }
    public DateTime? InspectionExpiryDate { get; set; }
    private int? _inspectionReminderDays;

    public int? InspectionReminderDays
    {
        get => _inspectionReminderDays;
        set
        {
            _inspectionReminderDays = value;
            HasInspectionReminderDays = true;
        }
    }

    internal bool HasInspectionReminderDays { get; private set; }
    public string? Note { get; set; }
    public string? ParentDeviceCode { get; set; }
}
