namespace VigorCrm.Domain.Entities;

public class Objective
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public string Priority { get; set; } = "medium"; // low|medium|high
    public string Status { get; set; } = "todo"; // todo|in_progress|completed|cancelled
    public Guid? AssigneeId { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Contact? Assignee { get; set; }
    public AppUser Creator { get; set; } = null!;
}

