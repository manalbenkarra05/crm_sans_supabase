namespace VigorCrm.Domain.Entities;

public class UserBadge
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public string? BadgeType { get; set; } // top_performer, rising_star, team_player, problem_solver, customer_favorite
    public DateTime AwardedAt { get; set; } = DateTime.UtcNow;
    public Guid? AwardedBy { get; set; }
    public string? Reason { get; set; }
    public bool Active { get; set; } = true;

    public AppUser? User { get; set; }
    public AppUser? Awarder { get; set; }
}

