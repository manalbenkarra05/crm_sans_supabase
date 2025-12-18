namespace VigorCrm.Domain.Entities;

public class Interaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string? Content { get; set; }
    public string? Subject { get; set; }
    public Guid? CreatedBy { get; set; } // Nullable selon la base de données
    public Guid? GroupId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? OccurredAt { get; set; } // Date/heure à laquelle l'interaction s'est produite
    public string WorkflowStatus { get; set; } = "pending"; // workflow_status dans la base

    // --- LOCK --- (propriétés virtuelles car colonnes n'existent pas dans la base actuelle)
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsLocked { get; set; } = false;
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? LockedBy { get; set; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime? LockedAt { get; set; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? LockReason { get; set; }

    public AppUser? Creator { get; set; }
    public AppGroup? Group { get; set; }
    public ICollection<InteractionTypeLink> TypeLinks { get; set; } = new List<InteractionTypeLink>();
    public ICollection<InteractionParticipant> Participants { get; set; } = new List<InteractionParticipant>();
}
public class InteractionType
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = null!;    // "call" | "email" | "meeting" | ...
    public string Label { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public ICollection<InteractionTypeLink> TypeLinks { get; set; } = new List<InteractionTypeLink>();
}

public class InteractionTypeLink
{
    public Guid InteractionId { get; set; }
    public Guid InteractionTypeId { get; set; }
    public Interaction Interaction { get; set; } = null!;
    public InteractionType InteractionType { get; set; } = null!;
}
