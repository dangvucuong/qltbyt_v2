using QLTBYT.API.Helpers;
using QLTBYT.API.Models.DTOs.Legal;
using Xunit;

namespace QLTBYT.API.Tests.Phase3;

public class LegalDocumentContentTests
{
    [Fact]
    public void HasContent_TrongHoanToan_LaSai()
    {
        Assert.False(LegalDocumentContent.HasContent(new CreateLegalDocumentRequest()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0")]
    public void HasContent_MaThietBiRong_LaSai(string? deviceCodes)
    {
        Assert.False(LegalDocumentContent.HasContent(new CreateLegalDocumentRequest
        {
            DeviceCodes = deviceCodes
        }));
    }

    [Fact]
    public void HasContent_CoThietBi_HoacGiaKhong_LaDung()
    {
        Assert.True(LegalDocumentContent.HasContent(new CreateLegalDocumentRequest { DeviceCodes = "7340" }));
        Assert.True(LegalDocumentContent.HasContent(new CreateLegalDocumentRequest { PriceWithVat = 0 }));
        Assert.True(LegalDocumentContent.HasContent(new CreateLegalDocumentRequest
        {
            InspectionCertificate = "  KD-01  "
        }));
    }
}
