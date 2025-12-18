using FluentValidation;

namespace VigorCrm.Application.Groups;

public class CreateGroupValidator : AbstractValidator<CreateGroupRequest>
{
    public CreateGroupValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Visibility).NotEmpty().MaximumLength(20);
    }
}

public class UpdateGroupValidator : AbstractValidator<UpdateGroupRequest>
{
    public UpdateGroupValidator()
    {
        RuleFor(x => x.Name).MaximumLength(150).When(x => x.Name is not null);
        RuleFor(x => x.Visibility).MaximumLength(20).When(x => x.Visibility is not null);
    }
}

public class AddMemberValidator : AbstractValidator<AddMemberRequest>
{
    public AddMemberValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.RoleInGroup).NotEmpty().MaximumLength(20);
    }
}

public class PatchMemberRoleValidator : AbstractValidator<PatchMemberRoleRequest>
{
    public PatchMemberRoleValidator()
    {
        RuleFor(x => x.RoleInGroup).NotEmpty().MaximumLength(20);
    }
}
