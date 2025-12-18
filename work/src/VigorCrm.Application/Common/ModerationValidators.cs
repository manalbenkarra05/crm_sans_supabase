using FluentValidation;

namespace VigorCrm.Application.Common;

public class LockRequestValidator : AbstractValidator<LockRequest>
{
    public LockRequestValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(500).When(x => x.Reason is not null);
    }
}
