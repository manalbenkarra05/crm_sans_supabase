namespace VigorCrm.Domain.Entities;

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecipientId { get; set; }      // employé (role user|admin)
    public Guid SenderId { get; set; }         // admin qui envoie
    public string Title { get; set; } = null!;
    public string Body { get; set; } = null!;
    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public AppUser Recipient { get; set; } = null!;
    public AppUser Sender { get; set; } = null!;
}
