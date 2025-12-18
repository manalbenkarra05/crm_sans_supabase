namespace VigorCrm.Domain.Entities;

public class ModerationLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AdminId { get; set; }
    public string TargetType { get; set; } = null!; // "group" | "interaction" | "chat_session"
    public string TargetId { get; set; } = null!;
    public string Action { get; set; } = null!;     // "lock" | "unlock" | "close"
    public string? Reason { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    public AppUser Admin { get; set; } = null!;
}
