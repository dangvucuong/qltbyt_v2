using FluentValidation;
using QLTBYT.API.Models.DTOs.Organization;

namespace QLTBYT.API.Validators;

public class CreateOrganizationRequestValidator : AbstractValidator<CreateOrganizationRequest>
{
    public CreateOrganizationRequestValidator()
    {
        RuleFor(x => x.Email).OptionalEmail();
    }
}

public class UpdateOrganizationRequestValidator : AbstractValidator<UpdateOrganizationRequest>
{
    public UpdateOrganizationRequestValidator()
    {
        RuleFor(x => x.Email).OptionalEmail();
    }
}
