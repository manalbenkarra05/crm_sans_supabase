namespace VigorCrm.Domain.Entities;

public class Message
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? AuthorId { get; set; } // author_id dans la base (peut être null)
    public Guid? SenderId { get; set; } // sender_id dans la base (peut être null)
    public Guid? InteractionId { get; set; }   // optionnel: rattacher à une interaction
    public Guid? GroupId { get; set; } // group_id dans la base
    public string? Subject { get; set; }
    public string Body { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid? ReplyToMessageId { get; set; } // reply_to_message_id dans la base

    public AppUser? Author { get; set; } // Navigation vers author_id
    public AppUser? Sender { get; set; } // Navigation vers sender_id (si différent de author)
    public Interaction? Interaction { get; set; }
    public AppGroup? Group { get; set; }
    public Message? ReplyToMessage { get; set; }
    public ICollection<MessageReceipt> Receipts { get; set; } = new List<MessageReceipt>();
}
