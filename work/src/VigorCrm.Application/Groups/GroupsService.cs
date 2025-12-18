using Microsoft.EntityFrameworkCore;
using VigorCrm.Application.Common;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Groups;

public interface IGroupsService
{
    Task<PagedResult<GroupListItem>> GetAllAsync(string? search, string? visibility, int page, int pageSize);
    Task<GroupDetails?> GetByIdAsync(Guid id);
    Task<GroupDetails> CreateAsync(Guid currentUserId, CreateGroupRequest req);
    Task<GroupDetails> UpdateAsync(Guid id, UpdateGroupRequest req);
    Task DeleteAsync(Guid id);

    Task<GroupDetails> AddMemberAsync(Guid groupId, AddMemberRequest req);
    Task<GroupDetails> RemoveMemberAsync(Guid groupId, Guid userId);
    Task<GroupDetails> PatchMemberRoleAsync(Guid groupId, Guid userId, string roleInGroup);

    // Moderation
    Task<LockStateDto> LockAsync(Guid groupId, Guid adminUserId, string? reason);
    Task<LockStateDto> UnlockAsync(Guid groupId, Guid adminUserId);
}

public class GroupsService : IGroupsService
{
    private readonly CrmDbContext _db;
    public GroupsService(CrmDbContext db) { _db = db; }

    public async Task<PagedResult<GroupListItem>> GetAllAsync(string? search, string? visibility, int page, int pageSize)
    {
        var q = _db.AppGroups.Include(g => g.Members).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(g => g.Name.Contains(search) || (g.Description ?? "").Contains(search));

        if (!string.IsNullOrWhiteSpace(visibility))
            q = q.Where(g => g.Visibility == visibility);

        var total = await q.CountAsync();

        var items = await q
            .OrderBy(g => g.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(g => new GroupListItem(
                g.Id, g.Name, g.Description, g.Visibility, g.CreatedBy, g.CreatedAt, g.Members.Count))
            .ToListAsync();

        return new PagedResult<GroupListItem>(items, total, page, pageSize);
    }

    public async Task<GroupDetails?> GetByIdAsync(Guid id)
    {
        var g = await _db.AppGroups.FirstOrDefaultAsync(x => x.Id == id);
        if (g is null) return null;

        return new GroupDetails(
            g.Id, g.Name, g.Description, g.Visibility,
            g.CreatedBy, g.CreatedAt, g.UpdatedAt, g.ParentGroupId);
    }

    public async Task<GroupDetails> CreateAsync(Guid currentUserId, CreateGroupRequest req)
    {
        var g = new AppGroup
        {
            Name = req.Name,
            Description = req.Description,
            Visibility = req.Visibility,
            ParentGroupId = req.ParentGroupId,
            CreatedBy = currentUserId
        };
        _db.AppGroups.Add(g);
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(g.Id))!;
    }

    public async Task<GroupDetails> UpdateAsync(Guid id, UpdateGroupRequest req)
    {
        var g = await _db.AppGroups.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Groupe introuvable.");

        if (req.Name is not null) g.Name = req.Name;
        if (req.Description is not null) g.Description = req.Description;
        if (req.Visibility is not null) g.Visibility = req.Visibility;
        if (req.ParentGroupId.HasValue) g.ParentGroupId = req.ParentGroupId;

        g.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(id))!;
    }

    public async Task DeleteAsync(Guid id)
    {
        var g = await _db.AppGroups.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Groupe introuvable.");

        _db.AppGroups.Remove(g);
        await _db.SaveChangesAsync();
    }

    public async Task<GroupDetails> AddMemberAsync(Guid groupId, AddMemberRequest req)
    {
        var g = await _db.AppGroups.FirstOrDefaultAsync(x => x.Id == groupId)
            ?? throw new KeyNotFoundException("Groupe introuvable.");
        var u = await _db.AppUsers.FirstOrDefaultAsync(x => x.Id == req.UserId)
            ?? throw new KeyNotFoundException("Utilisateur introuvable.");

        var exists = await _db.GroupMembers.AnyAsync(x => x.GroupId == groupId && x.UserId == req.UserId);
        if (!exists)
        {
            _db.GroupMembers.Add(new GroupMember
            {
                GroupId = groupId,
                UserId = req.UserId,
                RoleInGroup = string.IsNullOrWhiteSpace(req.RoleInGroup) ? "member" : req.RoleInGroup,
                JoinedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        return (await GetByIdAsync(groupId))!;
    }

    public async Task<GroupDetails> RemoveMemberAsync(Guid groupId, Guid userId)
    {
        var gm = await _db.GroupMembers
            .FirstOrDefaultAsync(x => x.GroupId == groupId && x.UserId == userId)
            ?? throw new KeyNotFoundException("Membre introuvable dans ce groupe.");

        _db.GroupMembers.Remove(gm);
        await _db.SaveChangesAsync();

        return (await GetByIdAsync(groupId))!;
    }

    public async Task<GroupDetails> PatchMemberRoleAsync(Guid groupId, Guid userId, string roleInGroup)
    {
        var gm = await _db.GroupMembers
            .FirstOrDefaultAsync(x => x.GroupId == groupId && x.UserId == userId)
            ?? throw new KeyNotFoundException("Membre introuvable dans ce groupe.");

        gm.RoleInGroup = roleInGroup;
        await _db.SaveChangesAsync();

        return (await GetByIdAsync(groupId))!;
    }

    // --- Moderation ---

    public async Task<LockStateDto> LockAsync(Guid groupId, Guid adminUserId, string? reason)
    {
        var g = await _db.AppGroups.FirstOrDefaultAsync(x => x.Id == groupId)
            ?? throw new KeyNotFoundException("Groupe introuvable.");
        if (!g.IsLocked)
        {
            g.IsLocked   = true;
            g.LockedBy   = adminUserId;
            g.LockedAt   = DateTime.UtcNow;
            g.LockReason = reason;
            g.UpdatedAt  = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        return new LockStateDto(g.IsLocked, g.LockedBy, g.LockedAt, g.LockReason);
    }

    public async Task<LockStateDto> UnlockAsync(Guid groupId, Guid adminUserId)
    {
        var g = await _db.AppGroups.FirstOrDefaultAsync(x => x.Id == groupId)
            ?? throw new KeyNotFoundException("Groupe introuvable.");
        if (g.IsLocked)
        {
            g.IsLocked   = false;
            g.LockedBy   = null;
            g.LockedAt   = null;
            g.LockReason = null;
            g.UpdatedAt  = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        return new LockStateDto(g.IsLocked, g.LockedBy, g.LockedAt, g.LockReason);
    }
}
