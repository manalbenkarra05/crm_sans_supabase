namespace VigorCrm.Domain.Entities;

public class GroupMember
{
    public Guid GroupId { get; set; }
    public Guid UserId { get; set; }
    public string RoleInGroup { get; set; } = "member";
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    public AppGroup Group { get; set; } = null!;
    public AppUser User { get; set; } = null!;
}
