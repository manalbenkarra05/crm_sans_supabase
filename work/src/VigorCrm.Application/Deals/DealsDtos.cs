namespace VigorCrm.Application.Deals;

public record DealListItem(Guid Id, string Title, string Stage, Guid OwnerId, Guid? CustomerId, string? CustomerName, decimal? Amount, string Currency, DateTime CloseDate, DateTime CreatedAt);
public record DealDetails(Guid Id, string Title, string Stage, Guid OwnerId, Guid? CustomerId, decimal? Amount, string Currency, DateTime CloseDate, DateTime CreatedAt, DateTime UpdatedAt, DealItemDto[] Items);

public record DealItemDto(Guid ProductId, string Sku, string Name, decimal UnitPrice, int Quantity, decimal LineTotal);

public record CreateDealRequest(string Title, Guid OwnerId, Guid? CustomerId, string? Stage, decimal? Amount, string? Currency, DateTime? CloseDate);
public record UpdateDealRequest(string? Title, Guid? OwnerId, Guid? CustomerId, string? Stage, decimal? Amount, string? Currency, DateTime? CloseDate);

public record AddDealItemRequest(Guid ProductId, int Quantity, decimal? UnitPriceOverride);
public record UpdateDealItemRequest(int Quantity, decimal? UnitPriceOverride);
