using Microsoft.EntityFrameworkCore;
using VigorCrm.Application.Common;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Deals;

public interface IDealsService
{
    Task<PagedResult<DealListItem>> ListAsync(string? search, string? stage, Guid? ownerId, Guid? customerId, DateTime? closeFrom, DateTime? closeTo, int page, int pageSize, Guid currentUserId, bool isAdmin);
    Task<DealDetails?> GetAsync(Guid id, Guid currentUserId, bool isAdmin);
    Task<DealDetails> CreateAsync(CreateDealRequest req, Guid currentUserId, bool isAdmin);
    Task<DealDetails> UpdateAsync(Guid id, UpdateDealRequest req, Guid currentUserId, bool isAdmin);
    Task<DealDetails> SetStageAsync(Guid id, string stage, Guid currentUserId, bool isAdmin);
    Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin);

    Task<DealDetails> AddItemAsync(Guid dealId, AddDealItemRequest req, Guid currentUserId, bool isAdmin);
    Task<DealDetails> UpdateItemAsync(Guid dealId, Guid productId, UpdateDealItemRequest req, Guid currentUserId, bool isAdmin);
    Task<DealDetails> RemoveItemAsync(Guid dealId, Guid productId, Guid currentUserId, bool isAdmin);
}

public class DealsService : IDealsService
{
    private readonly CrmDbContext _db;
    public DealsService(CrmDbContext db) { _db = db; }

    private IQueryable<Deal> Scoped(Guid currentUserId, bool isAdmin)
        => isAdmin ? _db.Deals : _db.Deals.Where(d => d.OwnerId == currentUserId);

    public async Task<PagedResult<DealListItem>> ListAsync(string? search, string? stage, Guid? ownerId, Guid? customerId, DateTime? closeFrom, DateTime? closeTo, int page, int pageSize, Guid currentUserId, bool isAdmin)
    {
        var q = Scoped(currentUserId, isAdmin);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(d => d.Title.Contains(search));
        if (!string.IsNullOrWhiteSpace(stage)) q = q.Where(d => d.Stage == stage);
        if (ownerId.HasValue) q = q.Where(d => d.OwnerId == ownerId.Value);
        if (customerId.HasValue) q = q.Where(d => d.CustomerId == customerId.Value);
        if (closeFrom.HasValue) q = q.Where(d => d.CloseDate >= closeFrom.Value);
        if (closeTo.HasValue) q = q.Where(d => d.CloseDate < closeTo.Value);

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(d => d.CreatedAt)
            .Include(d => d.Customer)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
        
        var result = items.Select(d => new DealListItem(
            d.Id, 
            d.Title, 
            d.Stage, 
            d.OwnerId, 
            d.CustomerId, 
            d.Customer != null ? (d.Customer.FirstName + " " + (d.Customer.LastName ?? "")).Trim() : null,
            d.Amount, 
            d.Currency, 
            d.CloseDate, 
            d.CreatedAt))
            .ToList();

        return new PagedResult<DealListItem>(result, total, page, pageSize);
    }

    public async Task<DealDetails?> GetAsync(Guid id, Guid currentUserId, bool isAdmin)
    {
        var d = await Scoped(currentUserId, isAdmin)
            .Include(x => x.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(x => x.Id == id);
        return d is null ? null : ToDetails(d);
    }

    public async Task<DealDetails> CreateAsync(CreateDealRequest req, Guid currentUserId, bool isAdmin)
    {
        if (req.CustomerId.HasValue)
        {
            var customerExists = await _db.Contacts.AnyAsync(x => x.Id == req.CustomerId.Value);
            if (!customerExists)
                throw new KeyNotFoundException("Client introuvable.");
        }

        var d = new Deal
        {
            Title = req.Title,
            OwnerId = isAdmin ? req.OwnerId : currentUserId,
            CustomerId = req.CustomerId,
            Stage = req.Stage ?? "new",
            Amount = req.Amount,
            Currency = req.Currency ?? "DZD",
            CloseDate = NormalizeDate(req.CloseDate ?? DateTime.UtcNow.AddDays(30))
        };
        _db.Deals.Add(d);
        await _db.SaveChangesAsync();
        return (await GetAsync(d.Id, currentUserId, isAdmin))!;
    }

    public async Task<DealDetails> UpdateAsync(Guid id, UpdateDealRequest req, Guid currentUserId, bool isAdmin)
    {
        var d = await Scoped(currentUserId, isAdmin).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Deal introuvable.");

        if (req.Title is not null) d.Title = req.Title;
        if (req.OwnerId.HasValue && isAdmin) d.OwnerId = req.OwnerId.Value;
        if (req.CustomerId.HasValue)
        {
            var customerExists = await _db.Contacts.AnyAsync(x => x.Id == req.CustomerId.Value);
            if (!customerExists)
                throw new KeyNotFoundException("Client introuvable.");
            d.CustomerId = req.CustomerId.Value;
        }
        if (req.Stage is not null) d.Stage = req.Stage;
        if (req.Amount.HasValue) d.Amount = req.Amount.Value;
        if (req.Currency is not null) d.Currency = req.Currency;
        if (req.CloseDate.HasValue) d.CloseDate = NormalizeDate(req.CloseDate.Value);
        d.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return (await GetAsync(id, currentUserId, isAdmin))!;
    }

    public async Task<DealDetails> SetStageAsync(Guid id, string stage, Guid currentUserId, bool isAdmin)
    {
        var d = await Scoped(currentUserId, isAdmin).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Deal introuvable.");
        d.Stage = stage;
        d.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (await GetAsync(id, currentUserId, isAdmin))!;
    }

    public async Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin)
    {
        var d = await Scoped(currentUserId, isAdmin).Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Deal introuvable.");
        _db.DealItems.RemoveRange(d.Items);
        _db.Deals.Remove(d);
        await _db.SaveChangesAsync();
    }

    public async Task<DealDetails> AddItemAsync(Guid dealId, AddDealItemRequest req, Guid currentUserId, bool isAdmin)
    {
        var d = await Scoped(currentUserId, isAdmin).Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == dealId)
            ?? throw new KeyNotFoundException("Deal introuvable.");
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == req.ProductId)
            ?? throw new KeyNotFoundException("Produit introuvable.");

        var unit = req.UnitPriceOverride ?? p.UnitPrice;
        var line = unit * req.Quantity;

        var existing = await _db.DealItems.FirstOrDefaultAsync(x => x.DealId == dealId && x.ProductId == req.ProductId);
        if (existing is null)
        {
            _db.DealItems.Add(new DealItem
            {
                DealId = dealId,
                ProductId = req.ProductId,
                UnitPrice = unit,
                Quantity = req.Quantity,
                LineTotal = line
            });
        }
        else
        {
            existing.UnitPrice = unit;
            existing.Quantity = req.Quantity;
            existing.LineTotal = line;
        }

        await _db.SaveChangesAsync();
        return (await GetAsync(dealId, currentUserId, isAdmin))!;
    }

    public async Task<DealDetails> UpdateItemAsync(Guid dealId, Guid productId, UpdateDealItemRequest req, Guid currentUserId, bool isAdmin)
    {
        var di = await _db.DealItems.Include(x => x.Product)
            .FirstOrDefaultAsync(x => x.DealId == dealId && x.ProductId == productId);
        if (di is null) throw new KeyNotFoundException("Ligne introuvable.");

        var hasAccess = await Scoped(currentUserId, isAdmin).AnyAsync(d => d.Id == dealId);
        if (!hasAccess) throw new UnauthorizedAccessException();

        var basePrice = req.UnitPriceOverride ?? di.UnitPrice; // garde ancien override si null
        di.UnitPrice = basePrice;
        di.Quantity = req.Quantity;
        di.LineTotal = basePrice * req.Quantity;

        await _db.SaveChangesAsync();
        return (await GetAsync(dealId, currentUserId, isAdmin))!;
    }

    public async Task<DealDetails> RemoveItemAsync(Guid dealId, Guid productId, Guid currentUserId, bool isAdmin)
    {
        var hasAccess = await Scoped(currentUserId, isAdmin).AnyAsync(d => d.Id == dealId);
        if (!hasAccess) throw new UnauthorizedAccessException();

        var di = await _db.DealItems.FirstOrDefaultAsync(x => x.DealId == dealId && x.ProductId == productId)
            ?? throw new KeyNotFoundException("Ligne introuvable.");
        _db.DealItems.Remove(di);
        await _db.SaveChangesAsync();
        return (await GetAsync(dealId, currentUserId, isAdmin))!;
    }

    private static DealDetails ToDetails(Deal d)
        => new DealDetails(
            d.Id, d.Title, d.Stage, d.OwnerId, d.CustomerId, d.Amount, d.Currency, d.CloseDate, d.CreatedAt, d.UpdatedAt,
            d.Items.Select(i => new DealItemDto(i.ProductId, i.Product.Sku, i.Product.Name, i.UnitPrice, i.Quantity, i.LineTotal)).ToArray()
        );

    private static DateTime NormalizeDate(DateTime? value)
    {
        if (!value.HasValue) return DateTime.UtcNow.AddDays(30);
        var dt = value.Value;
        if (dt.Kind == DateTimeKind.Utc) return dt;
        if (dt.Kind == DateTimeKind.Local) return dt.ToUniversalTime();
        return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
    }
}
