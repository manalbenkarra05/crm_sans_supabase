namespace VigorCrm.Domain.Entities;

public class CustomerFeedback
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CustomerId { get; set; }
    public Guid? OrderId { get; set; }
    public int Rating { get; set; }           // 1..5
    public string? Comment { get; set; }
    public string Sentiment { get; set; } = "neutral"; // heuristic: negative|neutral|positive
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public AppUser Customer { get; set; } = null!;
    public Order? Order { get; set; }
}
