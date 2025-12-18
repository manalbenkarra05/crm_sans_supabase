namespace VigorCrm.Domain.Entities;

public class DealItem
{
    public Guid DealId { get; set; }
    public Guid ProductId { get; set; }

    public decimal UnitPrice { get; set; }     // snapshot du prix
    public int Quantity { get; set; } = 1;
    public decimal LineTotal { get; set; }     // UnitPrice * Quantity (pré-calculé)

    public Deal Deal { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
