namespace VigorCrm.Domain.Entities;

public class ProductInventoryTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProductId { get; set; }
    public string Kind { get; set; } = "in"; // in|out|adjust
    public int Quantity { get; set; }
    public string? Reason { get; set; }
    public Guid? ReferenceId { get; set; } // ex: Order.Id
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    public Product Product { get; set; } = null!;
}
