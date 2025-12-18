namespace VigorCrm.Domain.Entities;

public class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public string Status { get; set; } = "open";    // open|in_progress|resolved|closed
    public Guid OpenedBy { get; set; }              // AppUser (external or staff)
    public Guid? AssignedTo { get; set; }           // agent interne
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public AppUser OpenedByUser { get; set; } = null!;
    public AppUser? Assignee { get; set; }
}
