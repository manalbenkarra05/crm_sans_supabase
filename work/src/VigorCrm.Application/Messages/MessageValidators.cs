using FluentValidation;

namespace VigorCrm.Application.Messages;

public class CreateMessageValidator : AbstractValidator<CreateMessageRequest>
{
    public CreateMessageValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(8000);
        RuleForEach(x => x.Recipients).NotEmpty();
        RuleFor(x => x.Subject).MaximumLength(255).When(x => x.Subject is not null);
    }
}

public class UpdateMessageStatusValidator : AbstractValidator<UpdateMessageStatusRequest>
{
    public UpdateMessageStatusValidator()
    {
        RuleFor(x => x.Status).Must(s => s is "sent" or "delivered" or "read")
            .WithMessage("status doit être 'sent', 'delivered' ou 'read'.");
    }
}
