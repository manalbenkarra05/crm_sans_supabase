using Microsoft.EntityFrameworkCore;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Contacts;

/// <summary>
/// Service pour gérer la conversion des contacts en utilisateurs
/// </summary>
public interface IContactUserService
{
    /// <summary>
    /// Obtient ou crée un utilisateur pour un contact donné
    /// Si le contact a déjà un UserId, retourne cet utilisateur
    /// Sinon, crée un nouvel utilisateur avec le rôle "external" et le lie au contact
    /// </summary>
    Task<AppUser> GetOrCreateUserForContactAsync(Guid contactId, Guid currentUserId);
    
    /// <summary>
    /// Obtient l'ID de l'utilisateur associé à un contact
    /// Retourne null si le contact n'est pas lié à un utilisateur
    /// </summary>
    Task<Guid?> GetUserIdForContactAsync(Guid contactId);
}

public class ContactUserService : IContactUserService
{
    private readonly CrmDbContext _db;

    public ContactUserService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<AppUser> GetOrCreateUserForContactAsync(Guid contactId, Guid currentUserId)
    {
        var contact = await _db.Contacts
            .FirstOrDefaultAsync(c => c.Id == contactId)
            ?? throw new KeyNotFoundException("Contact introuvable.");

        // Si le contact a déjà un UserId, retourner cet utilisateur
        if (contact.UserId.HasValue)
        {
            var existingUser = await _db.AppUsers
                .FirstOrDefaultAsync(u => u.Id == contact.UserId.Value);
            if (existingUser != null)
                return existingUser;
        }

        // Vérifier si un utilisateur existe déjà avec cet email
        if (!string.IsNullOrWhiteSpace(contact.Email))
        {
            var existingUserByEmail = await _db.AppUsers
                .FirstOrDefaultAsync(u => u.Email == contact.Email);
            if (existingUserByEmail != null)
            {
                // Lier le contact à cet utilisateur
                contact.UserId = existingUserByEmail.Id;
                await _db.SaveChangesAsync();
                return existingUserByEmail;
            }
        }

        // Créer un nouvel utilisateur pour ce contact
        var externalRole = await _db.AppRoles
            .FirstOrDefaultAsync(r => r.Name == "external")
            ?? throw new InvalidOperationException("Le rôle 'external' n'existe pas. Veuillez le créer d'abord.");

        // Générer un mot de passe temporaire (l'utilisateur devra le changer)
        var tempPassword = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());

        var newUser = new AppUser
        {
            Email = contact.Email ?? $"{contact.FirstName}.{contact.LastName}@contact.local",
            FirstName = contact.FirstName,
            LastName = contact.LastName,
            Phone = contact.Phone,
            PasswordHash = tempPassword,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.AppUsers.Add(newUser);
        await _db.SaveChangesAsync();

        // Assigner le rôle "external"
        _db.UserRoles.Add(new UserRole
        {
            UserId = newUser.Id,
            RoleId = externalRole.Id
        });

        // Lier le contact à l'utilisateur
        contact.UserId = newUser.Id;
        
        // Créer un lien dans contact_user_link
        _db.ContactUserLinks.Add(new ContactUserLink
        {
            ContactId = contact.Id,
            UserId = newUser.Id,
            LinkedBy = currentUserId,
            LinkedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        return newUser;
    }

    public async Task<Guid?> GetUserIdForContactAsync(Guid contactId)
    {
        var contact = await _db.Contacts
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == contactId);
        
        return contact?.UserId;
    }
}

