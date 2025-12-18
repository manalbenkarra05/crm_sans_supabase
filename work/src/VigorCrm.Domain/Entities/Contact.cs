namespace VigorCrm.Domain.Entities;

public class Company
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = default!;
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<Contact> Contacts { get; set; } = new List<Contact>();
}

public class Contact
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FirstName { get; set; } = default!;
    public string? LastName  { get; set; }
    public string? Email    { get; set; }
    public string? Phone    { get; set; }
    public string? Company { get; set; }  // text field in DB
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public string? Notes { get; set; }
    public Guid OwnerId { get; set; }
    public Guid? UserId { get; set; } // Si ce contact est également un utilisateur
    public bool IsActive { get; set; } = true;
    public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public AppUser Owner { get; set; } = null!;
    public AppUser? User { get; set; } // Navigation vers l'utilisateur si lié
    public ICollection<ContactUserLink> UserLinks { get; set; } = new List<ContactUserLink>();
}

public class ContactUserLink
{
    public Guid ContactId { get; set; }
    public Guid UserId { get; set; }
    public DateTime LinkedAt { get; set; } = DateTime.UtcNow;
    public Guid? LinkedBy { get; set; } // Utilisateur qui a créé le lien

    public Contact Contact { get; set; } = null!;
    public AppUser User { get; set; } = null!;
    public AppUser? Linker { get; set; }
}
