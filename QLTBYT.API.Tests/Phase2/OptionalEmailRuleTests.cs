using QLTBYT.API.Models.DTOs.Organization;
using QLTBYT.API.Models.DTOs.Personnel;
using QLTBYT.API.Validators;

namespace QLTBYT.API.Tests.Phase2;

public class OptionalEmailRuleTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("qa.valid@example.com")]
    public void Blank_Or_Valid_Email_Is_Accepted(string? email)
    {
        var personnel = new CreatePersonnelRequestValidator().Validate(new CreatePersonnelRequest
        {
            FullName = "A",
            Email = email
        });
        var organization = new CreateOrganizationRequestValidator().Validate(new CreateOrganizationRequest
        {
            Name = "A",
            Email = email
        });

        Assert.True(personnel.IsValid);
        Assert.True(organization.IsValid);
    }

    [Fact]
    public void Invalid_Email_Is_Rejected_On_Personnel_And_Organization()
    {
        const string invalid = "qa-not-an-email";

        var createPerson = new CreatePersonnelRequestValidator().Validate(new CreatePersonnelRequest
        {
            FullName = "A",
            Email = invalid
        });
        var updatePerson = new UpdatePersonnelRequestValidator().Validate(new UpdatePersonnelRequest
        {
            Email = invalid
        });
        var createOrg = new CreateOrganizationRequestValidator().Validate(new CreateOrganizationRequest
        {
            Name = "A",
            Email = invalid
        });
        var updateOrg = new UpdateOrganizationRequestValidator().Validate(new UpdateOrganizationRequest
        {
            Email = invalid
        });

        Assert.False(createPerson.IsValid);
        Assert.False(updatePerson.IsValid);
        Assert.False(createOrg.IsValid);
        Assert.False(updateOrg.IsValid);
        Assert.Contains("Email không đúng định dạng.", createPerson.Errors.Select(e => e.ErrorMessage));
        Assert.Contains("Email không đúng định dạng.", updateOrg.Errors.Select(e => e.ErrorMessage));
    }
}
