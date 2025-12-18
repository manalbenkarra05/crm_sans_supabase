namespace VigorCrm.Application.Admin;

public record TopSellerDto(Guid ProductId, string Sku, string Name, int QuantitySold, decimal Revenue);
public record LowStockDto(Guid ProductId, string Sku, string Name, int QuantityOnHand, int ReorderThreshold);
public record InventoryFlowDto(int Inbound, int Outbound, int Adjustments);

public record StockSalesSummaryDto(
    int TotalProducts,
    int ActiveProducts,
    int TotalQuantityOnHand,
    int TotalSoldPeriod,
    decimal RevenuePeriod,
    InventoryFlowDto Flow,
    TopSellerDto[] TopSellers,
    LowStockDto[] LowStocks);
