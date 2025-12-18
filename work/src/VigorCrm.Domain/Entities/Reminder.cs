namespace VigorCrm.Domain.Entities;

public class Reminder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = null!;
    public string? Description { get; set; }

    public Guid CreatedBy { get; set; }
    public Guid AssignedTo { get; set; }

    public Guid? RelatedUserId { get; set; }
    public Guid? RelatedGroupId { get; set; }
    public Guid? RelatedInteractionId { get; set; }

    public DateTime DueAt { get; set; }                 // échéance
    public DateOnly ReminderDate { get; set; }          // mapped from DueAt.Date
    public TimeOnly ReminderTime { get; set; }          // mapped from DueAt.TimeOfDay
    public string Status { get; set; } = "pending";     // pending | done | canceled
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public AppUser Creator { get; set; } = null!;
    public AppUser Assignee { get; set; } = null!;
    public AppUser? RelatedUser { get; set; }
    public AppGroup? RelatedGroup { get; set; }
    public Interaction? RelatedInteraction { get; set; }
}
