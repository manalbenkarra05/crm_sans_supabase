using VigorCrm.Domain.Entities.Base;

namespace VigorCrm.Domain.Entities;

public class StockMovement : AuditableEntity
{
    public long Id { get; set; }
    public Guid ProductId { get; set; }
    // IN, OUT, ADJUST
    public string Type { get; set; } = "IN";
    public int Quantity { get; set; }
    public string? Reason { get; set; } // "purchase", "sale", "return", "manual"…

    public Product? Product { get; set; }
}
