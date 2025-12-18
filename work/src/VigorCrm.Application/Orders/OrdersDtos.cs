namespace VigorCrm.Application.Orders;

public record OrderItemRequest(Guid ProductId, int Quantity);
public record CreateOrderRequest(string Currency, OrderItemRequest[] Items);
public record UpdateOrderStatusRequest(string Status);

public record OrderItemDto(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);
public record OrderDetailsDto(Guid Id, string Currency, string Status, DateTime CreatedAt, decimal TotalAmount, OrderItemDto[] Items);
public record OrderListItem(Guid Id, DateTime CreatedAt, string Status, decimal TotalAmount, string Currency);
