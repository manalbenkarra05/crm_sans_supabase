using Microsoft.EntityFrameworkCore;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Admin;

public interface IAdminModerationService
{
    Task LockGroupAsync(Guid adminId, Guid groupId, string reason);
    Task UnlockGroupAsync(Guid adminId, Guid groupId, string reason);
    Task LockInteractionAsync(Guid adminId, Guid interactionId, string reason);
    Task UnlockInteractionAsync(Guid adminId, Guid interactionId, string reason);
    Task CloseChatSessionAsync(Guid adminId, Guid sessionId, string reason);
}

public class AdminModerationService : IAdminModerationService
{
    private readonly CrmDbContext _db;
    public AdminModerationService(CrmDbContext db) { _db = db; }

    public async Task LockGroupAsync(Guid adminId, Guid groupId, string reason)
    {
        var g = await _db.AppGroups.FirstOrDefaultAsync(x => x.Id == groupId) ?? throw new KeyNotFoundException("Groupe introuvable.");
        if (!g.IsLocked)
        {
            g.IsLocked = true; g.LockedBy = adminId; g.LockedAt = DateTime.UtcNow; g.LockReason = reason;
            _db.ModerationLogs.Add(new ModerationLog{ AdminId = adminId, TargetType="group", TargetId=groupId.ToString(), Action="lock", Reason=reason});
            await _db.SaveChangesAsync();
        }
    }

    public async Task UnlockGroupAsync(Guid adminId, Guid groupId, string reason)
    {
        var g = await _db.AppGroups.FirstOrDefaultAsync(x => x.Id == groupId) ?? throw new KeyNotFoundException("Groupe introuvable.");
        if (g.IsLocked)
        {
            g.IsLocked = false; g.LockedBy = null; g.LockedAt = null; g.LockReason = null;
            _db.ModerationLogs.Add(new ModerationLog{ AdminId = adminId, TargetType="group", TargetId=groupId.ToString(), Action="unlock", Reason=reason});
            await _db.SaveChangesAsync();
        }
    }

    public async Task LockInteractionAsync(Guid adminId, Guid interactionId, string reason)
    {
        var it = await _db.Interactions.FirstOrDefaultAsync(x => x.Id == interactionId) ?? throw new KeyNotFoundException("Interaction introuvable.");
        if (!it.IsLocked)
        {
            it.IsLocked = true; it.LockedBy = adminId; it.LockedAt = DateTime.UtcNow; it.LockReason = reason;
            _db.ModerationLogs.Add(new ModerationLog{ AdminId = adminId, TargetType="interaction", TargetId=interactionId.ToString(), Action="lock", Reason=reason});
            await _db.SaveChangesAsync();
        }
    }

    public async Task UnlockInteractionAsync(Guid adminId, Guid interactionId, string reason)
    {
        var it = await _db.Interactions.FirstOrDefaultAsync(x => x.Id == interactionId) ?? throw new KeyNotFoundException("Interaction introuvable.");
        if (it.IsLocked)
        {
            it.IsLocked = false; it.LockedBy = null; it.LockedAt = null; it.LockReason = null;
            _db.ModerationLogs.Add(new ModerationLog{ AdminId = adminId, TargetType="interaction", TargetId=interactionId.ToString(), Action="unlock", Reason=reason});
            await _db.SaveChangesAsync();
        }
    }

    public async Task CloseChatSessionAsync(Guid adminId, Guid sessionId, string reason)
    {
        var s = await _db.ChatSessions.FirstOrDefaultAsync(x => x.Id == sessionId) ?? throw new KeyNotFoundException("Session introuvable.");
        if (!s.IsClosed)
        {
            s.IsClosed = true; s.ClosedAt = DateTime.UtcNow;
            _db.ModerationLogs.Add(new ModerationLog{ AdminId = adminId, TargetType="chat_session", TargetId=sessionId.ToString(), Action="close", Reason=reason});
            await _db.SaveChangesAsync();
        }
    }
}
