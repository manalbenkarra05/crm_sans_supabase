namespace VigorCrm.Domain.Entities;

public class Deal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = null!;
    public Guid OwnerId { get; set; }          // commercial responsable
    public Guid? CustomerId { get; set; }      // Contact
    public string Stage { get; set; } = "new"; // new|qualified|proposal|won|lost
    public decimal? Amount { get; set; }       // total calculé ou saisi
    public string Currency { get; set; } = "DZD";

    public DateTime CloseDate { get; set; } = DateTime.UtcNow.AddDays(30);
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public AppUser Owner { get; set; } = null!;
    public Contact? Customer { get; set; }

    public ICollection<DealItem> Items { get; set; } = new List<DealItem>();
}
