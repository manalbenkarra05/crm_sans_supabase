using FluentValidation;

namespace VigorCrm.Application.Profile;

public class UpdateProfileValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileValidator()
    {
        RuleFor(x => x.FirstName).MaximumLength(100).When(x => x.FirstName is not null);
        RuleFor(x => x.LastName).MaximumLength(100).When(x => x.LastName is not null);
        RuleFor(x => x.Phone).MaximumLength(50).When(x => x.Phone is not null);
        RuleFor(x => x.JobTitle).MaximumLength(150).When(x => x.JobTitle is not null);
        RuleFor(x => x.Bio).MaximumLength(2000).When(x => x.Bio is not null);

        RuleFor(x => x.DefaultHomeView)
            .Must(v => v is null or "dashboard" or "pipeline" or "reminders")
            .WithMessage("defaultHomeView doit être 'dashboard', 'pipeline' ou 'reminders'.");

        RuleFor(x => x.CrmFocus)
            .Must(v => v is null or "prospection" or "suivi_client" or "support")
            .WithMessage("crmFocus doit être 'prospection', 'suivi_client' ou 'support'.");
    }
}
