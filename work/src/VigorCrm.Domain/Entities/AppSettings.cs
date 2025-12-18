namespace VigorCrm.Domain.Entities;

public class AppSettings
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = null!;
    public string Value { get; set; } = null!;
    public string? Category { get; set; } // general, notifications, security, email, database, api
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

