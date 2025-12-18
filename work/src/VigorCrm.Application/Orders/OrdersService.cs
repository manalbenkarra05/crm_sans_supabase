using Microsoft.EntityFrameworkCore;
using VigorCrm.Application.Common;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Orders;

public interface IOrdersService
{
    Task<OrderDetailsDto> CreateAsync(Guid customerId, CreateOrderRequest req);
    Task<OrderDetailsDto?> GetAsync(Guid orderId, Guid currentUserId, bool isAdmin);
    Task<PagedResult<OrderListItem>> ListMyAsync(Guid customerId, int page, int pageSize);
    Task<OrderDetailsDto> UpdateStatusAsync(Guid orderId, string status); // réservé aux admins/agents
}

public class OrdersService : IOrdersService
{
    private readonly CrmDbContext _db;
    public OrdersService(CrmDbContext db) { _db = db; }

    public async Task<OrderDetailsDto> CreateAsync(Guid customerId, CreateOrderRequest req)
    {
        var prodIds = req.Items.Select(i => i.ProductId).ToArray();
        var products = await _db.Products.Where(p => prodIds.Contains(p.Id) && p.IsActive).ToListAsync();
        if (products.Count != prodIds.Distinct().Count())
            throw new InvalidOperationException("Produit invalide ou inactif.");

        var order = new Order
        {
            CustomerId = customerId,
            Currency = req.Currency,
            Status = "pending"
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        decimal total = 0m;
        foreach (var it in req.Items)
        {
            var p = products.First(x => x.Id == it.ProductId);
            var unit = p.UnitPrice;
            var line = unit * it.Quantity;
            total += line;

            _db.OrderItems.Add(new OrderItem
            {
                OrderId = order.Id,
                ProductId = p.Id,
                UnitPrice = unit,
                Quantity = it.Quantity,
                TotalPrice = line
            });
        }
        order.TotalAmount = total;
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return await Materialize(order.Id);
    }

    public async Task<OrderDetailsDto?> GetAsync(Guid orderId, Guid currentUserId, bool isAdmin)
    {
        var o = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == orderId);
        if (o is null) return null;
        if (!isAdmin && o.CustomerId != currentUserId) return null;
        return await Materialize(orderId);
    }

    public async Task<PagedResult<OrderListItem>> ListMyAsync(Guid customerId, int page, int pageSize)
    {
        var q = _db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId);
        var total = await q.CountAsync();
        var items = await q.OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(o => new OrderListItem(o.Id, o.CreatedAt, o.Status, o.TotalAmount, o.Currency))
            .ToListAsync();

        return new PagedResult<OrderListItem>(items, total, page, pageSize);
    }

    public async Task<OrderDetailsDto> UpdateStatusAsync(Guid orderId, string status)
    {
        var o = await _db.Orders.FirstOrDefaultAsync(x => x.Id == orderId)
            ?? throw new KeyNotFoundException("Commande introuvable.");
        o.Status = status;
        o.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return await Materialize(orderId);
    }

    private async Task<OrderDetailsDto> Materialize(Guid orderId)
    {
        var o = await _db.Orders
            .Include(x => x.Items).ThenInclude(i => i.Product)
            .AsNoTracking()
            .FirstAsync(x => x.Id == orderId);

        var items = o.Items.Select(i =>
            new OrderItemDto(i.ProductId, i.Product.Name, i.UnitPrice, (int)i.Quantity, i.TotalPrice)).ToArray();

        return new OrderDetailsDto(o.Id, o.Currency, o.Status, o.CreatedAt, o.TotalAmount, items);
    }
}
