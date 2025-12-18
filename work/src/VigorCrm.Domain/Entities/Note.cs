namespace VigorCrm.Domain.Entities;

public class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = null!;
    public string? Content { get; set; }
    public Guid CreatedBy { get; set; }
    public Guid? RelatedUserId { get; set; }
    public Guid? RelatedGroupId { get; set; }
    public Guid? RelatedInteractionId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public AppUser Creator { get; set; } = null!;
    public AppUser? RelatedUser { get; set; }
    public AppGroup? RelatedGroup { get; set; }
    public Interaction? RelatedInteraction { get; set; }
}
