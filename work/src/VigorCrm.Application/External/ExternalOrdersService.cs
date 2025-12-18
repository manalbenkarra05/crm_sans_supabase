using Microsoft.EntityFrameworkCore;
using FluentValidation;
using VigorCrm.Infrastructure.Persistence;
using VigorCrm.Domain.Entities;

namespace VigorCrm.Application.External;

public interface IExternalOrdersService
{
    Task<OrderResponse> CreateAsync(CreateOrderRequest req, CancellationToken ct = default);
    Task<OrderResponse?> GetAsync(Guid orderId, Guid customerId, CancellationToken ct = default);
}

public class ExternalOrdersService : IExternalOrdersService
{
    private readonly CrmDbContext _db;
    private readonly IValidator<CreateOrderRequest> _createValidator;

    public ExternalOrdersService(CrmDbContext db, IValidator<CreateOrderRequest> createValidator)
    {
        _db = db;
        _createValidator = createValidator;
    }

    public async Task<OrderResponse> CreateAsync(CreateOrderRequest req, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(req, ct);

        // Vérifier client
        var customer = await _db.AppUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == req.CustomerId && u.IsActive, ct);
        if (customer is null)
            throw new InvalidOperationException("Client inexistant ou inactif.");

        // Charger produits
        var productIds = req.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.Id) && p.IsActive)
            .ToListAsync(ct);

        if (products.Count != productIds.Count)
            throw new InvalidOperationException("Un ou plusieurs produits sont introuvables/inactifs.");

        // Construire la commande
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = req.CustomerId,
            CreatedAt = DateTime.UtcNow,
            Status = "pending",
            Currency = req.Currency ?? "DZD",
            Items = new List<OrderItem>()
        };

        decimal total = 0m;
        foreach (var it in req.Items)
        {
            var prod = products.First(p => p.Id == it.ProductId);
            var unitPrice = it.UnitPrice ?? prod.UnitPrice;
            var line = new OrderItem
            {
                OrderId = order.Id,
                ProductId = prod.Id,
                UnitPrice = unitPrice,
                Quantity = it.Quantity,
                TotalPrice = unitPrice * it.Quantity
            };
            total += line.TotalPrice;
            order.Items.Add(line);
        }

        order.TotalAmount = total;

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        return await MapAsync(order.Id, ct);
    }

    public async Task<OrderResponse?> GetAsync(Guid orderId, Guid customerId, CancellationToken ct = default)
    {
        var order = await _db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerId == customerId, ct);

        return order is null ? null : new OrderResponse
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            Status = order.Status,
            Currency = order.Currency,
            TotalAmount = order.TotalAmount,
            CreatedAt = order.CreatedAt,
            Items = order.Items.Select(i => new OrderItemResponse
            {
                ProductId = i.ProductId,
                Sku = i.Product?.Sku,
                Name = i.Product?.Name,
                UnitPrice = i.UnitPrice,
                Quantity = (int)i.Quantity,
                LineTotal = i.TotalPrice
            }).ToList()
        };
    }

    private async Task<OrderResponse> MapAsync(Guid orderId, CancellationToken ct)
        => (await GetAsync(orderId, Guid.Empty, ct))!; // customerId ignoré dans ce helper
}

// ---------------- DTOs & Validators ----------------

public record CreateOrderRequest(Guid CustomerId, string? Currency, List<CreateOrderItem> Items);

public record CreateOrderItem(Guid ProductId, int Quantity, decimal? UnitPrice);

public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty();
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ProductId).NotEmpty();
            item.RuleFor(i => i.Quantity).GreaterThan(0);
            item.RuleFor(i => i.UnitPrice).GreaterThan(0).When(i => i.UnitPrice.HasValue);
        });
        RuleFor(x => x.Currency).MaximumLength(8).When(x => !string.IsNullOrWhiteSpace(x.Currency));
    }
}

public record OrderResponse
{
    public Guid Id { get; init; }
    public Guid CustomerId { get; init; }
    public string Status { get; init; } = "pending";
    public string? Currency { get; init; }
    public decimal TotalAmount { get; init; }
    public DateTime? CreatedAt { get; init; }
    public List<OrderItemResponse> Items { get; init; } = new();
}

public record OrderItemResponse
{
    public Guid ProductId { get; init; }
    public string? Sku { get; init; }
    public string? Name { get; init; }
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public decimal LineTotal { get; init; }
}
