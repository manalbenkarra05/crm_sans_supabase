using FluentValidation;

namespace VigorCrm.Application.Orders;

public class CreateOrderValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.Currency).NotEmpty().MaximumLength(8);
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(p => p.ProductId).NotEmpty();
            i.RuleFor(p => p.Quantity).GreaterThan(0);
        });
    }
}

public class UpdateOrderStatusValidator : AbstractValidator<UpdateOrderStatusRequest>
{
    public UpdateOrderStatusValidator()
    {
        RuleFor(x => x.Status).NotEmpty().Must(s => s is "pending" or "paid" or "cancelled" or "fulfilled");
    }
}
