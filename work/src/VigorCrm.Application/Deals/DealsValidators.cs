using FluentValidation;

namespace VigorCrm.Application.Deals;

public class CreateDealValidator : AbstractValidator<CreateDealRequest>
{
    public CreateDealValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.OwnerId).NotEmpty();
        RuleFor(x => x.Stage).Must(s => s is null or "new" or "qualified" or "proposal" or "won" or "lost")
            .WithMessage("stage doit être: new|qualified|proposal|won|lost");
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0).When(x => x.Amount.HasValue);
        RuleFor(x => x.Currency).MaximumLength(8).When(x => x.Currency is not null);
    }
}

public class UpdateDealValidator : AbstractValidator<UpdateDealRequest>
{
    public UpdateDealValidator()
    {
        RuleFor(x => x.Title).MaximumLength(200).When(x => x.Title is not null);
        RuleFor(x => x.Stage).Must(s => s is null or "new" or "qualified" or "proposal" or "won" or "lost")
            .WithMessage("stage doit être: new|qualified|proposal|won|lost");
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0).When(x => x.Amount.HasValue);
        RuleFor(x => x.Currency).MaximumLength(8).When(x => x.Currency is not null);
    }
}

public class AddDealItemValidator : AbstractValidator<AddDealItemRequest>
{
    public AddDealItemValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPriceOverride).GreaterThanOrEqualTo(0).When(x => x.UnitPriceOverride.HasValue);
    }
}

public class UpdateDealItemValidator : AbstractValidator<UpdateDealItemRequest>
{
    public UpdateDealItemValidator()
    {
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPriceOverride).GreaterThanOrEqualTo(0).When(x => x.UnitPriceOverride.HasValue);
    }
}
