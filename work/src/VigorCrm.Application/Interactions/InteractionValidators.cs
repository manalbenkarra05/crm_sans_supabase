using FluentValidation;

namespace VigorCrm.Application.Interactions;

public class CreateInteractionValidator : AbstractValidator<CreateInteractionRequest>
{
    public CreateInteractionValidator()
    {
        RuleFor(x => x.Content).MaximumLength(4000).When(x => x.Content is not null);
        RuleForEach(x => x.Types!).NotEmpty().MaximumLength(50);
    }
}

public class UpdateInteractionValidator : AbstractValidator<UpdateInteractionRequest>
{
    public UpdateInteractionValidator()
    {
        RuleFor(x => x.Content).MaximumLength(4000).When(x => x.Content is not null);
    }
}

public class AddTypeValidator : AbstractValidator<AddTypeRequest>
{
    public AddTypeValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
    }
}
