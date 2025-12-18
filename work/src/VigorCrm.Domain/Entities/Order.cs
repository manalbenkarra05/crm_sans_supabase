namespace VigorCrm.Domain.Entities;

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CustomerId { get; set; }               // AppUser.Id (role = external)
    public Guid CreatedBy { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "DZD";
    public string Status { get; set; } = "pending";     // pending|paid|cancelled|fulfilled
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public AppUser Customer { get; set; } = null!;
    public AppUser Creator { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
