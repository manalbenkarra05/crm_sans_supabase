namespace VigorCrm.Domain.Entities;

public class ActivityLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public Guid UserId { get; set; }
    public string Action { get; set; } = null!;         // created|updated|deleted|completed|reopened|commented|…
    public string Entity { get; set; } = null!;         // "note" | "reminder" | "interaction" | ...
    public string EntityId { get; set; } = null!;       // GUID en string (facilite le tri)
    public string? MetadataJson { get; set; }           // JSON libre

    public AppUser User { get; set; } = null!;
}
