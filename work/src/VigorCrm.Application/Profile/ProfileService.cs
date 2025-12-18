using Microsoft.EntityFrameworkCore;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Profile;

public interface IProfileService
{
    Task<UserProfileDto> GetAsync(Guid userId);
    Task<UserProfileDto> UpdateAsync(Guid userId, UpdateProfileRequest req);
}

public class ProfileService : IProfileService
{
    private readonly CrmDbContext _db;

    public ProfileService(CrmDbContext db)
    {
        _db = db;
    }

    public async Task<UserProfileDto> GetAsync(Guid userId)
    {
        var u = await _db.AppUsers
            .Include(x => x.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(x => x.Id == userId)
            ?? throw new KeyNotFoundException("Utilisateur introuvable.");

        return ToDto(u);
    }

    public async Task<UserProfileDto> UpdateAsync(Guid userId, UpdateProfileRequest req)
    {
        var u = await _db.AppUsers
            .Include(x => x.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(x => x.Id == userId)
            ?? throw new KeyNotFoundException("Utilisateur introuvable.");

        if (req.FirstName is not null) u.FirstName = req.FirstName;
        if (req.LastName is not null) u.LastName = req.LastName;
        if (req.Phone is not null) u.Phone = req.Phone;
        if (req.JobTitle is not null) u.JobTitle = req.JobTitle;
        if (req.Bio is not null) u.Bio = req.Bio;
        if (req.DefaultHomeView is not null) u.DefaultHomeView = req.DefaultHomeView;
        if (req.CrmFocus is not null) u.CrmFocus = req.CrmFocus;
        u.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ToDto(u);
    }

    private static UserProfileDto ToDto(Domain.Entities.AppUser u)
        => new(
            u.Id,
            u.Email,
            u.FirstName,
            u.LastName,
            u.Phone,
            u.JobTitle,
            u.Bio,
            u.DefaultHomeView,
            u.CrmFocus,
            u.UserRoles.Select(r => r.Role.Name).ToArray()
        );
}
