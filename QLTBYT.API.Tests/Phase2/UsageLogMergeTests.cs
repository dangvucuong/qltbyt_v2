using QLTBYT.API.Helpers;
using Xunit;

namespace QLTBYT.API.Tests.Phase2;

public class UsageLogMergeTests
{
    [Fact]
    public void Apply_TuChoi_KhiCaHaiTrong_KeCaBanGhiDaCo()
    {
        var ex = Assert.Throws<InvalidOperationException>(() =>
            UsageLogMerge.Apply(8, 2, null, null, isNew: false));

        Assert.Equal(UsageLogMerge.RequireValueMessage, ex.Message);
    }

    [Fact]
    public void Apply_TuChoi_KhiTaoMoiMaCaHaiTrong()
    {
        Assert.Throws<InvalidOperationException>(() =>
            UsageLogMerge.Apply(null, null, null, null, isNew: true));
    }

    [Fact]
    public void Apply_GiuGiaTriCu_KhiChiCapNhatMotTruong()
    {
        var chiGio = UsageLogMerge.Apply(8, 2, 5, null, isNew: false);
        Assert.Equal(5, chiGio.Hours);
        Assert.Equal(2, chiGio.Sessions);

        var chiCa = UsageLogMerge.Apply(8, 2, null, 4, isNew: false);
        Assert.Equal(8, chiCa.Hours);
        Assert.Equal(4, chiCa.Sessions);
    }

    [Fact]
    public void Apply_ChapNhanSoKhong_VaTaoMoiVoiMotTruong()
    {
        var veKhong = UsageLogMerge.Apply(8, 2, 0, null, isNew: false);
        Assert.Equal(0, veKhong.Hours);
        Assert.Equal(2, veKhong.Sessions);

        var taoMoi = UsageLogMerge.Apply(null, null, null, 1, isNew: true);
        Assert.Null(taoMoi.Hours);
        Assert.Equal(1, taoMoi.Sessions);
    }
}
