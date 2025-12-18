using Microsoft.EntityFrameworkCore;
using VigorCrm.Application.Common;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Products;

public interface IProductsService
{
    Task<PagedResult<ProductListItem>> ListAsync(string? search, bool? active, int page, int pageSize);
    Task<ProductDetails?> GetAsync(Guid id);
    Task<ProductDetails> CreateAsync(CreateProductRequest req);
    Task<ProductDetails> UpdateAsync(Guid id, UpdateProductRequest req);
    Task DeleteAsync(Guid id);
}

public class ProductsService : IProductsService
{
    private readonly CrmDbContext _db;
    public ProductsService(CrmDbContext db) { _db = db; }

    public async Task<PagedResult<ProductListItem>> ListAsync(string? search, bool? active, int page, int pageSize)
    {
        var q = _db.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => p.Sku.Contains(search) || p.Name.Contains(search) || (p.Description ?? "").Contains(search));
        if (active.HasValue)
            q = q.Where(p => p.IsActive == active.Value);

        var total = await q.CountAsync();
        var items = await q.OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new ProductListItem(p.Id, p.Sku, p.Name, p.UnitPrice, p.Currency, p.IsActive))
            .ToListAsync();

        return new PagedResult<ProductListItem>(items, total, page, pageSize);
    }

    public async Task<ProductDetails?> GetAsync(Guid id)
        => await _db.Products.Where(p => p.Id == id)
            .Select(p => new ProductDetails(p.Id, p.Sku, p.Name, p.Description, p.UnitPrice, p.Currency, p.IsActive, p.CreatedAt, p.UpdatedAt))
            .FirstOrDefaultAsync();

    public async Task<ProductDetails> CreateAsync(CreateProductRequest req)
    {
        var p = new Product
        {
            Sku = req.Sku, Name = req.Name, Description = req.Description,
            UnitPrice = req.UnitPrice, Currency = req.Currency
        };
        _db.Products.Add(p);
        await _db.SaveChangesAsync();
        return (await GetAsync(p.Id))!;
    }

    public async Task<ProductDetails> UpdateAsync(Guid id, UpdateProductRequest req)
    {
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Produit introuvable.");

        if (req.Sku is not null) p.Sku = req.Sku;
        if (req.Name is not null) p.Name = req.Name;
        if (req.Description is not null) p.Description = req.Description;
        if (req.UnitPrice.HasValue) p.UnitPrice = req.UnitPrice.Value;
        if (req.Currency is not null) p.Currency = req.Currency;
        if (req.IsActive.HasValue) p.IsActive = req.IsActive.Value;
        p.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return (await GetAsync(id))!;
    }

    public async Task DeleteAsync(Guid id)
    {
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Produit introuvable.");
        _db.Products.Remove(p);
        await _db.SaveChangesAsync();
    }
}
