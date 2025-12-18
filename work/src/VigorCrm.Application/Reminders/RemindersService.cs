using Microsoft.EntityFrameworkCore;
using VigorCrm.Infrastructure.Persistence;
using VigorCrm.Domain.Entities;

namespace VigorCrm.Application.Reminders;

public interface IRemindersService
{
    Task<IEnumerable<ReminderDto>> ListAsync(Guid? assignedTo, string? status, DateTime? from, DateTime? to, Guid? relatedUserId, Guid? relatedGroupId, Guid? relatedInteractionId, int limit = 100, Guid? currentUserId = null, bool isAdmin = false);
    Task<ReminderDto?> GetAsync(Guid id);
    Task<ReminderDto> CreateAsync(Guid currentUserId, CreateReminderRequest req);
    Task<ReminderDto> UpdateAsync(Guid id, UpdateReminderRequest req);
    Task<ReminderDto> SetStatusAsync(Guid id, string status);
    Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin);
}

public class RemindersService : IRemindersService
{
    private readonly CrmDbContext _db;
    public RemindersService(CrmDbContext db) { _db = db; }

    public async Task<IEnumerable<ReminderDto>> ListAsync(Guid? assignedTo, string? status, DateTime? from, DateTime? to, Guid? relatedUserId, Guid? relatedGroupId, Guid? relatedInteractionId, int limit = 100, Guid? currentUserId = null, bool isAdmin = false)
    {
        var q = _db.Reminders.AsQueryable();
        
        // Filtrer selon l'utilisateur (sauf admin qui voit tout)
        if (!isAdmin && currentUserId.HasValue)
        {
            q = q.Where(r => 
                r.AssignedTo == currentUserId.Value || // L'utilisateur est assigné
                r.CreatedBy == currentUserId.Value    // L'utilisateur est créateur
            );
        }
        
        if (assignedTo.HasValue) q = q.Where(r => r.AssignedTo == assignedTo);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(r => r.Status == status);
        if (from.HasValue) q = q.Where(r => r.DueAt >= from.Value);
        if (to.HasValue) q = q.Where(r => r.DueAt < to.Value);
        if (relatedUserId.HasValue) q = q.Where(r => r.RelatedUserId == relatedUserId);
        if (relatedGroupId.HasValue) q = q.Where(r => r.RelatedGroupId == relatedGroupId);
        if (relatedInteractionId.HasValue) q = q.Where(r => r.RelatedInteractionId == relatedInteractionId);

        return await q.OrderBy(r => r.DueAt).Take(limit)
            .Select(r => new ReminderDto(r.Id, r.Title, r.Description, r.CreatedBy, r.AssignedTo, r.RelatedUserId, r.RelatedGroupId, r.RelatedInteractionId, r.DueAt, r.Status, r.CreatedAt, r.UpdatedAt))
            .ToListAsync();
    }

    public async Task<ReminderDto?> GetAsync(Guid id)
        => await _db.Reminders.Where(r => r.Id == id)
            .Select(r => new ReminderDto(r.Id, r.Title, r.Description, r.CreatedBy, r.AssignedTo, r.RelatedUserId, r.RelatedGroupId, r.RelatedInteractionId, r.DueAt, r.Status, r.CreatedAt, r.UpdatedAt))
            .FirstOrDefaultAsync();

    public async Task<ReminderDto> CreateAsync(Guid currentUserId, CreateReminderRequest req)
    {
        var r = new Reminder
        {
            Title = req.Title,
            Description = req.Description,
            CreatedBy = currentUserId,
            AssignedTo = req.AssignedTo,
            DueAt = req.DueAt,
            ReminderDate = DateOnly.FromDateTime(req.DueAt),
            ReminderTime = TimeOnly.FromDateTime(req.DueAt),
            RelatedUserId = req.RelatedUserId,
            RelatedGroupId = req.RelatedGroupId,
            RelatedInteractionId = req.RelatedInteractionId
        };
        _db.Reminders.Add(r);
        await _db.SaveChangesAsync();
        return (await GetAsync(r.Id))!;
    }

    public async Task<ReminderDto> UpdateAsync(Guid id, UpdateReminderRequest req)
    {
        var r = await _db.Reminders.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException("Rappel introuvable.");
        if (req.Title is not null) r.Title = req.Title;
        if (req.Description is not null) r.Description = req.Description;
        if (req.AssignedTo.HasValue) r.AssignedTo = req.AssignedTo.Value;
        if (req.DueAt.HasValue)
        {
            r.DueAt = req.DueAt.Value;
            r.ReminderDate = DateOnly.FromDateTime(req.DueAt.Value);
            r.ReminderTime = TimeOnly.FromDateTime(req.DueAt.Value);
        }
        if (req.RelatedUserId.HasValue) r.RelatedUserId = req.RelatedUserId;
        if (req.RelatedGroupId.HasValue) r.RelatedGroupId = req.RelatedGroupId;
        if (req.RelatedInteractionId.HasValue) r.RelatedInteractionId = req.RelatedInteractionId;
        if (req.Status is not null) r.Status = req.Status;
        r.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return (await GetAsync(id))!;
    }

    public async Task<ReminderDto> SetStatusAsync(Guid id, string status)
    {
        var r = await _db.Reminders.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException("Rappel introuvable.");
        r.Status = status;
        r.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (await GetAsync(id))!;
    }

    public async Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin)
    {
        var r = await _db.Reminders.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException("Rappel introuvable.");
        if (!isAdmin && r.CreatedBy != currentUserId && r.AssignedTo != currentUserId)
            throw new UnauthorizedAccessException("Vous ne pouvez supprimer que vos propres rappels ou être administrateur.");
        _db.Reminders.Remove(r);
        await _db.SaveChangesAsync();
    }
}
