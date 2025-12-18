using FluentValidation;

namespace VigorCrm.Application.Reminders;

public class CreateReminderValidator : AbstractValidator<CreateReminderRequest>
{
    public CreateReminderValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AssignedTo).NotEmpty();
        RuleFor(x => x.DueAt).NotEmpty();
    }
}

public class UpdateReminderValidator : AbstractValidator<UpdateReminderRequest>
{
    public UpdateReminderValidator()
    {
        RuleFor(x => x.Title).MaximumLength(200).When(x => x.Title is not null);
        RuleFor(x => x.Status).Must(s => s is null or "pending" or "done" or "canceled")
            .WithMessage("status doit être 'pending', 'done' ou 'canceled'.");
    }
}

public class PatchReminderStatusValidator : AbstractValidator<PatchReminderStatusRequest>
{
    public PatchReminderStatusValidator()
    {
        RuleFor(x => x.Status).Must(s => s is "pending" or "done" or "canceled")
            .WithMessage("status doit être 'pending', 'done' ou 'canceled'.");
    }
}
