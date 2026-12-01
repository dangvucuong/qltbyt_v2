using QLTBYT.API.Models.DTOs.Legal;

namespace QLTBYT.API.Helpers;

/// <summary>
/// Hồ sơ pháp lý phải có ít nhất thiết bị hoặc một thông tin giấy tờ/giá.
/// Không có trạng thái bản nháp trên ThongtinHS.
/// </summary>
public static class LegalDocumentContent
{
    public const string RequireContentMessage = "Nhập ít nhất thiết bị hoặc một thông tin hồ sơ.";

    public static bool HasContent(CreateLegalDocumentRequest request)
    {
        if (HasDevice(request.DeviceCodes))
            return true;

        if (request.PriceWithVat is not null || request.PriceWithoutVat is not null)
            return true;

        return HasText(request.InspectionCertificate)
            || HasText(request.ImportPermit)
            || HasText(request.ImportPermitExpiry)
            || HasText(request.CirculationPermit)
            || HasText(request.CirculationPermitExpiry)
            || HasText(request.CertificateOfOrigin)
            || HasText(request.OriginCountryId)
            || HasText(request.QualityCertificate)
            || HasText(request.ManufactureYear)
            || HasText(request.CustomsDeclaration)
            || HasText(request.PackingList)
            || HasText(request.BillOfLading)
            || HasText(request.ImportInvoice)
            || HasText(request.SalesInvoice)
            || HasText(request.BiddingInfo)
            || HasText(request.DepreciationInfo)
            || HasText(request.FundingSource);
    }

    private static bool HasDevice(string? deviceCodes)
    {
        var value = deviceCodes?.Trim();
        return !string.IsNullOrEmpty(value) && value != "0";
    }

    private static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);
}
