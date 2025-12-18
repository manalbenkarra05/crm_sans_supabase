namespace VigorCrm.Domain.Entities;

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Sku { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "DZD";
    public bool IsActive { get; set; } = true;
    public int QuantityOnHand { get; set; }         // stock courant
    public int ReorderThreshold { get; set; } = 10; // alerte rupture
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public Guid OwnerId { get; set; }

    public AppUser Owner { get; set; } = null!;
    public ICollection<DealItem> DealItems { get; set; } = new List<DealItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public ICollection<ProductInventoryTransaction> InventoryTransactions { get; set; } = new List<ProductInventoryTransaction>();
}
