using Microsoft.EntityFrameworkCore;
using VigorCrm.Application.Auth;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Users;

public interface IUsersService
{
    Task<PagedResult<UserDto>> GetAllAsync(string? search, bool? active, int page, int pageSize);
    Task<UserDetailsDto?> GetByIdAsync(Guid id);
    Task<UserDetailsDto> CreateAsync(CreateUserRequest req);
    Task<UserDetailsDto> UpdateAsync(Guid id, UpdateUserRequest req);
    Task<UserDetailsDto> SetStatusAsync(Guid id, bool isActive);
    Task DeleteAsync(Guid id);
}

public class UsersService : IUsersService
{
    private readonly CrmDbContext _db;
    public UsersService(CrmDbContext db) { _db = db; }

    public async Task<PagedResult<UserDto>> GetAllAsync(string? search, bool? active, int page, int pageSize)
    {
        var q = _db.AppUsers.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(u => u.Email.Contains(search) || (u.FirstName ?? "").Contains(search) || (u.LastName ?? "").Contains(search));
        if (active.HasValue)
            q = q.Where(u => u.IsActive == active.Value);

        var total = await q.CountAsync();
        var items = await q
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserDto(
                u.Id, u.Email, u.FirstName, u.LastName, u.IsActive,
                u.UserRoles.Select(r => r.Role.Name).ToArray()
            ))
            .ToListAsync();

        return new PagedResult<UserDto>(items, total, page, pageSize);
    }

    public async Task<UserDetailsDto?> GetByIdAsync(Guid id)
    {
        var u = await _db.AppUsers.Include(x => x.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (u is null) return null;
        return ToDetails(u);
    }

    public async Task<UserDetailsDto> CreateAsync(CreateUserRequest req)
    {
        if (await _db.AppUsers.AnyAsync(x => x.Email == req.Email))
            throw new InvalidOperationException("Email déjà utilisé.");

        var user = new AppUser
        {
            Email = req.Email,
            FirstName = req.FirstName,
            LastName = req.LastName,
            Phone = req.Phone,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            IsActive = req.IsActive
        };

        _db.AppUsers.Add(user);

        var roles = req.Roles?.Length > 0 ? req.Roles! : new[] { "user" };
        var roleEntities = await _db.AppRoles.Where(r => roles.Contains(r.Name)).ToListAsync();
        foreach (var role in roleEntities)
            _db.UserRoles.Add(new UserRole { User = user, Role = role });

        await _db.SaveChangesAsync();
        return ToDetails(user, roleEntities.Select(r => r.Name).ToArray());
    }

    public async Task<UserDetailsDto> UpdateAsync(Guid id, UpdateUserRequest req)
    {
        var u = await _db.AppUsers.Include(x => x.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Utilisateur introuvable.");

        if (req.FirstName is not null) u.FirstName = req.FirstName;
        if (req.LastName is not null) u.LastName = req.LastName;
        if (req.Phone is not null) u.Phone = req.Phone;
        if (req.IsActive.HasValue) u.IsActive = req.IsActive.Value;
        u.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ToDetails(u);
    }

    public async Task<UserDetailsDto> SetStatusAsync(Guid id, bool isActive)
    {
        var u = await _db.AppUsers.Include(x => x.UserRoles).ThenInclude(ur => ur.Role).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Utilisateur introuvable.");

        u.IsActive = isActive;
        u.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ToDetails(u);
    }

    public async Task DeleteAsync(Guid id)
    {
        var u = await _db.AppUsers
            .Include(x => x.UserRoles)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Utilisateur introuvable.");

        // Vérifier si l'utilisateur est le dernier admin
        var isAdmin = u.UserRoles.Any(ur => ur.Role.Name == "admin");
        if (isAdmin)
        {
            var adminCount = await _db.UserRoles
                .Include(ur => ur.Role)
                .Where(ur => ur.Role.Name == "admin")
                .Select(ur => ur.UserId)
                .Distinct()
                .CountAsync();
            
            if (adminCount <= 1)
                throw new InvalidOperationException("Impossible de supprimer le dernier administrateur.");
        }

        // Supprimer les rôles associés
        _db.UserRoles.RemoveRange(u.UserRoles);

        // Supprimer l'utilisateur
        _db.AppUsers.Remove(u);
        await _db.SaveChangesAsync();
    }

    private static UserDetailsDto ToDetails(AppUser u, string[]? roles = null)
        => new UserDetailsDto(
            u.Id, u.Email, u.FirstName, u.LastName, u.Phone, u.IsActive,
            roles ?? u.UserRoles.Select(r => r.Role.Name).ToArray(),
            u.CreatedAt);
}
