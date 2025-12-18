namespace VigorCrm.Domain.Entities;

public class AppGroup
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string Visibility { get; set; } = "public";
    public Guid CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public Guid? ParentGroupId { get; set; }

    // --- LOCK --- (propriétés virtuelles car colonnes n'existent pas dans la base actuelle)
    // Ces propriétés retournent des valeurs par défaut car les colonnes n'existent pas dans la base de données
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsLocked { get; set; } = false;
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? LockedBy { get; set; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTime? LockedAt { get; set; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string? LockReason { get; set; }

    public AppUser Creator { get; set; } = null!;
    public AppGroup? ParentGroup { get; set; }
    public ICollection<GroupMember> Members { get; set; } = new List<GroupMember>();
}
