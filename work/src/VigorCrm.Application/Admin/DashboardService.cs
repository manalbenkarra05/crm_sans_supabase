using Microsoft.EntityFrameworkCore;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Admin;

public interface IAdminDashboardService
{
    Task<StockSalesSummaryDto> GetStockSalesSummaryAsync(DateTime from, DateTime to, int top = 10);
}

public class AdminDashboardService : IAdminDashboardService
{
    private readonly CrmDbContext _db;
    public AdminDashboardService(CrmDbContext db) { _db = db; }

    public async Task<StockSalesSummaryDto> GetStockSalesSummaryAsync(DateTime from, DateTime to, int top = 10)
    {
        var totalProducts = await _db.Products.CountAsync();
        var activeProducts = await _db.Products.CountAsync(p => p.IsActive);
        var totalQoh = await _db.Products.SumAsync(p => (int?)p.QuantityOnHand) ?? 0;

        var sold = await _db.OrderItems
            .Where(oi => _db.Orders.Any(o => o.Id == oi.OrderId && o.CreatedAt >= from && o.CreatedAt < to && o.Status != "cancelled"))
            .GroupBy(oi => oi.ProductId)
            .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity), Rev = g.Sum(x => x.TotalPrice) })
            .ToListAsync();

        var productLookup = await _db.Products
            .Select(p => new { p.Id, p.Sku, p.Name })
            .ToDictionaryAsync(p => p.Id, p => (p.Sku, p.Name));

        var topSellers = sold
            .OrderByDescending(s => s.Qty)
            .Take(top)
            .Select(s => new TopSellerDto(s.ProductId, productLookup[s.ProductId].Sku, productLookup[s.ProductId].Name, (int)s.Qty, s.Rev))
            .ToArray();

        var totalSoldPeriod = (int)sold.Sum(x => x.Qty);
        var revenue = sold.Sum(x => x.Rev);

        var tx = await _db.ProductInventoryTransactions
            .Where(t => t.OccurredAt >= from && t.OccurredAt < to)
            .GroupBy(t => t.Kind)
            .Select(g => new { Kind = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToListAsync();
        int inbound = tx.FirstOrDefault(x => x.Kind == "in")?.Qty ?? 0;
        int outbound = tx.FirstOrDefault(x => x.Kind == "out")?.Qty ?? 0;
        int adjust = tx.FirstOrDefault(x => x.Kind == "adjust")?.Qty ?? 0;

        var lowStocks = await _db.Products
            .Where(p => p.QuantityOnHand <= p.ReorderThreshold)
            .OrderBy(p => p.QuantityOnHand)
            .Take(50)
            .Select(p => new LowStockDto(p.Id, p.Sku, p.Name, p.QuantityOnHand, p.ReorderThreshold))
            .ToListAsync();

        return new StockSalesSummaryDto(
            totalProducts, activeProducts, totalQoh,
            totalSoldPeriod, revenue,
            new InventoryFlowDto(inbound, outbound, adjust),
            topSellers,
            lowStocks.ToArray()
        );
    }
}
