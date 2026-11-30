using QLTBYT.API.Helpers;

namespace QLTBYT.API.Tests.Phase1;

public class OrganizationScopeHelperTests
{
    [Fact]
    public void ParseOrganizationIds_Splits_Semicolon_List()
    {
        var ids = OrganizationScopeHelper.ParseOrganizationIds("1; 2;3");
        Assert.Equal(new List<int> { 1, 2, 3 }, ids);
    }

    [Fact]
    public void ParseOrganizationIds_Splits_Comma_List()
    {
        var ids = OrganizationScopeHelper.ParseOrganizationIds("18,9,36");
        Assert.Equal(new List<int> { 18, 9, 36 }, ids);
    }

    [Fact]
    public void NormalizeOrganizationIds_Unifies_Separators()
    {
        Assert.Equal("18;9;36", OrganizationScopeHelper.NormalizeOrganizationIds("18, 9;36"));
        Assert.Equal(string.Empty, OrganizationScopeHelper.NormalizeOrganizationIds("  "));
        Assert.Null(OrganizationScopeHelper.NormalizeOrganizationIds(null));
    }

    [Fact]
    public void IsOrganizationAllowed_Respects_List()
    {
        var allowed = new List<int> { 5, 10 };
        Assert.True(OrganizationScopeHelper.IsOrganizationAllowed(5, allowed));
        Assert.False(OrganizationScopeHelper.IsOrganizationAllowed(7, allowed));
    }
}
