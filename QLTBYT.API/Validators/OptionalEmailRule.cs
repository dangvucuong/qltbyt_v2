using System.ComponentModel.DataAnnotations;
using FluentValidation;

namespace QLTBYT.API.Validators;

internal static class OptionalEmailRule
{
    public static IRuleBuilderOptions<T, string?> OptionalEmail<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(value => string.IsNullOrWhiteSpace(value) || new EmailAddressAttribute().IsValid(value.Trim()))
            .WithMessage("Email không đúng định dạng.");
}
