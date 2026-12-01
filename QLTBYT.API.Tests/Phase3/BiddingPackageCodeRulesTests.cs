using QLTBYT.API.Helpers;
using Xunit;

namespace QLTBYT.API.Tests.Phase3;

public class BiddingPackageCodeRulesTests
{
    [Theory]
    [InlineData("QA", "QA")]
    [InlineData("QA", " qa ")]
    [InlineData("GT-2024-01", "gt-2024-01")]
    public void IsSame_TrungMa_KhongPhanBietHoaThuong(string existing, string incoming)
    {
        Assert.True(BiddingPackageCodeRules.IsSame(existing, incoming));
    }

    [Theory]
    [InlineData("QA", "QA-2")]
    [InlineData(null, "QA")]
    [InlineData("QA", "")]
    [InlineData("  ", "QA")]
    public void IsSame_KhacMa_HoacTrong(string? existing, string incoming)
    {
        Assert.False(BiddingPackageCodeRules.IsSame(existing, incoming));
    }
}
