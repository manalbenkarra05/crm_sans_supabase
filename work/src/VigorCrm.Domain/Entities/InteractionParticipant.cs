namespace VigorCrm.Domain.Entities;

public class InteractionParticipant
{
    public Guid InteractionId { get; set; }
    public Guid UserId { get; set; }
    public string ParticipantRole { get; set; } = "attendee"; // "attendee", "organizer", "admin"
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;

    public Interaction Interaction { get; set; } = null!;
    public AppUser User { get; set; } = null!;
}

