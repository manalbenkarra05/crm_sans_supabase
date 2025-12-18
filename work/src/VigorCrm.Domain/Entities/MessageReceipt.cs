namespace VigorCrm.Domain.Entities;

public class MessageReceipt
{
    public Guid MessageId { get; set; }
    public Guid RecipientId { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? SeenAt { get; set; }

    public Message Message { get; set; } = null!;
    public AppUser Recipient { get; set; } = null!;
}
