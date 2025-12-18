using FluentValidation;

namespace VigorCrm.Application.Contacts;

public class ContactCreateValidator : AbstractValidator<ContactCreateRequest>
{
    public ContactCreateValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Phone).MaximumLength(50).When(x => x.Phone is not null);
    }
}

public class ContactUpdateValidator : AbstractValidator<ContactUpdateRequest>
{
    public ContactUpdateValidator()
    {
        RuleFor(x => x.FirstName).MaximumLength(100).When(x => x.FirstName is not null);
        RuleFor(x => x.LastName).MaximumLength(100).When(x => x.LastName is not null);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(255).When(x => x.Email is not null);
        RuleFor(x => x.Phone).MaximumLength(50).When(x => x.Phone is not null);
    }
}

