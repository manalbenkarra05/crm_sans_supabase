using Microsoft.EntityFrameworkCore;
using VigorCrm.Application.Common;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Interactions;

public interface IInteractionsService
{
    Task<PagedResult<InteractionListItem>> GetAllAsync(string? search, string? type, Guid? groupId, Guid? createdBy, DateTime? from, DateTime? to, int page, int pageSize, Guid? currentUserId = null, bool isAdmin = false);
    Task<InteractionDetails?> GetByIdAsync(Guid id);
    Task<InteractionDetails> CreateAsync(Guid currentUserId, CreateInteractionRequest req);
    Task<InteractionDetails> UpdateAsync(Guid id, UpdateInteractionRequest req);
    Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin);
    Task<InteractionDetails> AddTypeAsync(Guid id, string code);
    Task<InteractionDetails> RemoveTypeAsync(Guid id, string code);

    // Moderation
    Task<LockStateDto> LockAsync(Guid interactionId, Guid adminUserId, string? reason);
    Task<LockStateDto> UnlockAsync(Guid interactionId, Guid adminUserId);
}

public class InteractionsService : IInteractionsService
{
    private readonly CrmDbContext _db;
    public InteractionsService(CrmDbContext db) { _db = db; }

    public async Task<PagedResult<InteractionListItem>> GetAllAsync(string? search, string? type, Guid? groupId, Guid? createdBy, DateTime? from, DateTime? to, int page, int pageSize, Guid? currentUserId = null, bool isAdmin = false)
    {
        var q = _db.Interactions
            .Include(i => i.TypeLinks)
                .ThenInclude(tl => tl.InteractionType)
            .Include(i => i.Creator)
            .AsQueryable();

        // Filtrer selon l'utilisateur (sauf admin qui voit tout)
        if (!isAdmin && currentUserId.HasValue)
        {
            q = q.Where(i => 
                i.CreatedBy == currentUserId.Value || // L'utilisateur est créateur
                (i.GroupId.HasValue && _db.GroupMembers.Any(gm => gm.GroupId == i.GroupId.Value && gm.UserId == currentUserId.Value)) || // L'utilisateur est membre du groupe
                _db.InteractionParticipants.Any(p => p.InteractionId == i.Id && p.UserId == currentUserId.Value) // L'utilisateur est participant
            );
        }

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(i => (i.Content ?? "").Contains(search));
        if (!string.IsNullOrWhiteSpace(type))
            q = q.Where(i => i.TypeLinks.Any(t => t.InteractionType.Code == type));
        if (groupId.HasValue)
            q = q.Where(i => i.GroupId == groupId.Value);
        if (createdBy.HasValue)
            q = q.Where(i => i.CreatedBy == createdBy.Value);
        if (from.HasValue)
            q = q.Where(i => i.CreatedAt >= from.Value);
        if (to.HasValue)
            q = q.Where(i => i.CreatedAt < to.Value);

        var total = await q.CountAsync();

        var items = await q.OrderByDescending(i => i.OccurredAt ?? i.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(i => new InteractionListItem(
                i.Id, i.Content, i.Subject, i.CreatedBy, i.GroupId,
                i.TypeLinks.Select(t => t.InteractionType.Code).ToArray(),
                i.CreatedAt, i.UpdatedAt, i.OccurredAt,
                i.Creator != null ? i.Creator.Email : null, 
                i.Creator != null ? i.Creator.FirstName : null, 
                i.Creator != null ? i.Creator.LastName : null))
            .ToListAsync();

        return new PagedResult<InteractionListItem>(items, total, page, pageSize);
    }

    public async Task<InteractionDetails?> GetByIdAsync(Guid id)
    {
        var it = await _db.Interactions
            .Include(i => i.TypeLinks)
                .ThenInclude(tl => tl.InteractionType)
            .Include(i => i.Participants)
                .ThenInclude(p => p.User)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (it is null) return null;

        return new InteractionDetails(
            it.Id, it.Content, it.Subject, it.CreatedBy, it.GroupId,
            it.TypeLinks.Select(t => t.InteractionType.Code).ToArray(),
            it.CreatedAt, it.UpdatedAt, it.OccurredAt,
            it.Participants.Select(p => new ParticipantDto(p.UserId, p.User.Email, p.User.FirstName, p.User.LastName, p.ParticipantRole, p.AddedAt)).ToArray());
    }

    public async Task<InteractionDetails> CreateAsync(Guid currentUserId, CreateInteractionRequest req)
    {
        var occurredAt = req.OccurredAt ?? DateTime.UtcNow;
        var it = new Interaction
        {
            Content = req.Content,
            Subject = req.Subject,
            GroupId = req.GroupId,
            CreatedBy = currentUserId,
            OccurredAt = occurredAt
        };
        _db.Interactions.Add(it);
        await _db.SaveChangesAsync();

        // Ajouter le créateur comme participant
        _db.InteractionParticipants.Add(new InteractionParticipant
        {
            InteractionId = it.Id,
            UserId = currentUserId,
            ParticipantRole = "organizer",
            AddedAt = DateTime.UtcNow
        });

        if (req.Types is { Length: > 0 })
        {
            var validTypes = await _db.InteractionTypes
                .Where(t => req.Types!.Contains(t.Code))
                .ToListAsync();

            foreach (var type in validTypes)
            {
                _db.InteractionTypeLinks.Add(new InteractionTypeLink
                {
                    InteractionId = it.Id,
                    InteractionTypeId = type.Id
                });
            }
        }
        await _db.SaveChangesAsync();

        return (await GetByIdAsync(it.Id))!;
    }

    public async Task<InteractionDetails> UpdateAsync(Guid id, UpdateInteractionRequest req)
    {
        var it = await _db.Interactions.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Interaction introuvable.");

        if (req.Content is not null) it.Content = req.Content;
        if (req.Subject is not null) it.Subject = req.Subject;
        if (req.GroupId.HasValue) it.GroupId = req.GroupId;
        if (req.OccurredAt.HasValue) it.OccurredAt = req.OccurredAt;
        it.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return (await GetByIdAsync(id))!;
    }

    public async Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin)
    {
        var it = await _db.Interactions
            .Include(x => x.TypeLinks)
            .Include(x => x.Participants)
            .FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Interaction introuvable.");

        // Seul le créateur ou un admin peut supprimer l'interaction
        if (!isAdmin && it.CreatedBy != currentUserId)
            throw new UnauthorizedAccessException("Vous ne pouvez supprimer que vos propres interactions.");

        // Supprimer d'abord les messages (et leurs reçus) liés à cette interaction
        var messages = await _db.Messages
            .Include(m => m.Receipts)
            .Where(m => m.InteractionId == id)
            .ToListAsync();

        if (messages.Count > 0)
        {
            var receipts = messages.SelectMany(m => m.Receipts).ToList();
            if (receipts.Count > 0)
            {
                _db.MessageReceipts.RemoveRange(receipts);
            }

            _db.Messages.RemoveRange(messages);
        }

        // Supprimer les participants liés à cette interaction
        if (it.Participants != null && it.Participants.Count > 0)
        {
            _db.InteractionParticipants.RemoveRange(it.Participants);
        }

        _db.InteractionTypeLinks.RemoveRange(it.TypeLinks);
        _db.Interactions.Remove(it);
        await _db.SaveChangesAsync();
    }

    public async Task<InteractionDetails> AddTypeAsync(Guid id, string code)
    {
        var it = await _db.Interactions.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Interaction introuvable.");
        var type = await _db.InteractionTypes.FirstOrDefaultAsync(t => t.Code == code)
            ?? throw new KeyNotFoundException("Type introuvable.");

        var exists = await _db.InteractionTypeLinks.AnyAsync(x => x.InteractionId == id && x.InteractionTypeId == type.Id);
        if (!exists)
        {
            _db.InteractionTypeLinks.Add(new InteractionTypeLink
            {
                InteractionId = id,
                InteractionTypeId = type.Id
            });
            await _db.SaveChangesAsync();
        }
        return (await GetByIdAsync(id))!;
    }

    public async Task<InteractionDetails> RemoveTypeAsync(Guid id, string code)
    {
        var type = await _db.InteractionTypes.FirstOrDefaultAsync(t => t.Code == code)
            ?? throw new KeyNotFoundException("Type introuvable.");
        var link = await _db.InteractionTypeLinks
            .FirstOrDefaultAsync(x => x.InteractionId == id && x.InteractionTypeId == type.Id)
            ?? throw new KeyNotFoundException("Lien type introuvable.");

        _db.InteractionTypeLinks.Remove(link);
        await _db.SaveChangesAsync();
        return (await GetByIdAsync(id))!;
    }

    // --- Moderation ---

    public async Task<LockStateDto> LockAsync(Guid interactionId, Guid adminUserId, string? reason)
    {
        var it = await _db.Interactions.FirstOrDefaultAsync(x => x.Id == interactionId)
            ?? throw new KeyNotFoundException("Interaction introuvable.");
        if (!it.IsLocked)
        {
            it.IsLocked   = true;
            it.LockedBy   = adminUserId;
            it.LockedAt   = DateTime.UtcNow;
            it.LockReason = reason;
            it.UpdatedAt  = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        return new LockStateDto(it.IsLocked, it.LockedBy, it.LockedAt, it.LockReason);
    }

    public async Task<LockStateDto> UnlockAsync(Guid interactionId, Guid adminUserId)
    {
        var it = await _db.Interactions.FirstOrDefaultAsync(x => x.Id == interactionId)
            ?? throw new KeyNotFoundException("Interaction introuvable.");
        if (it.IsLocked)
        {
            it.IsLocked   = false;
            it.LockedBy   = null;
            it.LockedAt   = null;
            it.LockReason = null;
            it.UpdatedAt  = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        return new LockStateDto(it.IsLocked, it.LockedBy, it.LockedAt, it.LockReason);
    }
}
