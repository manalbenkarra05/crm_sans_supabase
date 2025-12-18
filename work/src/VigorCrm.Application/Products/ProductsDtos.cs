namespace VigorCrm.Application.Products;

public record ProductListItem(Guid Id, string Sku, string Name, decimal UnitPrice, string Currency, bool IsActive);
public record ProductDetails(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    decimal UnitPrice,
    string Currency,
    bool IsActive,
    DateTime? CreatedAt,
    DateTime? UpdatedAt
);

public record CreateProductRequest(string Sku, string Name, decimal UnitPrice, string Currency, string? Description);
public record UpdateProductRequest(string? Sku, string? Name, decimal? UnitPrice, string? Currency, string? Description, bool? IsActive);
