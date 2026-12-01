using FluentValidation;
using QLTBYT.API.Models.DTOs.Personnel;

namespace QLTBYT.API.Validators;

public class CreatePersonnelRequestValidator : AbstractValidator<CreatePersonnelRequest>
{
    public CreatePersonnelRequestValidator()
    {
        RuleFor(x => x.Email).OptionalEmail();
    }
}

public class UpdatePersonnelRequestValidator : AbstractValidator<UpdatePersonnelRequest>
{
    public UpdatePersonnelRequestValidator()
    {
        RuleFor(x => x.Email).OptionalEmail();
    }
}
