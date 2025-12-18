using Microsoft.EntityFrameworkCore;
using VigorCrm.Application.Common;
using VigorCrm.Infrastructure.Persistence;
using VigorCrm.Domain.Entities;

namespace VigorCrm.Application.Objectives;

public interface IObjectivesService
{
    Task<PagedResult<ObjectiveListItem>> GetAllAsync(string? search, string? status, Guid? assigneeId, Guid? createdBy, int page, int pageSize, Guid currentUserId, bool isAdmin);
    Task<ObjectiveDetails?> GetByIdAsync(Guid id, Guid currentUserId, bool isAdmin);
    Task<ObjectiveDetails> CreateAsync(Guid currentUserId, CreateObjectiveRequest req);
    Task<ObjectiveDetails> UpdateAsync(Guid id, UpdateObjectiveRequest req, Guid currentUserId, bool isAdmin);
    Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin);
}

public class ObjectivesService : IObjectivesService
{
    private readonly CrmDbContext _db;
    public ObjectivesService(CrmDbContext db) => _db = db;

    public async Task<PagedResult<ObjectiveListItem>> GetAllAsync(string? search, string? status, Guid? assigneeId, Guid? createdBy, int page, int pageSize, Guid currentUserId, bool isAdmin)
    {
        var q = _db.Objectives
            .Include(o => o.Assignee)
            .Include(o => o.Creator)
            .AsQueryable();

        if (!isAdmin)
            q = q.Where(o => o.CreatedBy == currentUserId || o.AssigneeId == currentUserId);

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(o => o.Title.Contains(search) || (o.Description ?? "").Contains(search));
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(o => o.Status == status);
        if (assigneeId.HasValue)
            q = q.Where(o => o.AssigneeId == assigneeId.Value);
        if (createdBy.HasValue)
            q = q.Where(o => o.CreatedBy == createdBy.Value);

        var total = await q.CountAsync();

        var items = await q
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new ObjectiveListItem(
                o.Id,
                o.Title,
                o.Description,
                o.Status,
                o.Priority,
                o.AssigneeId,
                o.CreatedBy,
                o.DueDate,
                o.CreatedAt,
                o.UpdatedAt,
                o.CompletedAt,
                o.Assignee != null ? o.Assignee.Email : null,
                o.Assignee != null ? o.Assignee.FirstName : null,
                o.Assignee != null ? o.Assignee.LastName : null,
                o.Creator.Email,
                o.Creator.FirstName,
                o.Creator.LastName))
            .ToListAsync();

        return new PagedResult<ObjectiveListItem>(items, total, page, pageSize);
    }

    public async Task<ObjectiveDetails?> GetByIdAsync(Guid id, Guid currentUserId, bool isAdmin)
    {
        var o = await _db.Objectives
            .Include(obj => obj.Assignee)
            .Include(obj => obj.Creator)
            .FirstOrDefaultAsync(obj => obj.Id == id);
        if (o is null) return null;
        if (!isAdmin && o.CreatedBy != currentUserId && o.AssigneeId != currentUserId)
            throw new UnauthorizedAccessException("Accès refusé à cet objectif.");

        return ToDetails(o);
    }

    public async Task<ObjectiveDetails> CreateAsync(Guid currentUserId, CreateObjectiveRequest req)
    {
        if (!req.AssigneeId.HasValue)
            throw new InvalidOperationException("L'objectif doit être assigné à un contact.");
        var assigneeExists = await _db.Contacts.AnyAsync(x => x.Id == req.AssigneeId.Value);
        if (!assigneeExists)
            throw new KeyNotFoundException("Contact assigné introuvable.");

        var obj = new Objective
        {
            Title = req.Title,
            Description = req.Description,
            Status = req.Status ?? "todo",
            Priority = req.Priority ?? "medium",
            AssigneeId = req.AssigneeId,
            CreatedBy = currentUserId,
            DueDate = NormalizeDate(req.DueDate),
            CreatedAt = DateTime.UtcNow
        };
        _db.Objectives.Add(obj);
        await _db.SaveChangesAsync();

        return ToDetails(obj);
    }

    public async Task<ObjectiveDetails> UpdateAsync(Guid id, UpdateObjectiveRequest req, Guid currentUserId, bool isAdmin)
    {
        var obj = await _db.Objectives.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Objectif introuvable.");
        if (!isAdmin && obj.CreatedBy != currentUserId && obj.AssigneeId != currentUserId)
            throw new UnauthorizedAccessException("Accès refusé à cet objectif.");

        if (req.Title is not null) obj.Title = req.Title;
        if (req.Description is not null) obj.Description = req.Description;
        if (req.Status is not null) 
        {
            obj.Status = req.Status;
            if (req.Status == "completed" && obj.CompletedAt == null)
                obj.CompletedAt = DateTime.UtcNow;
            else if (req.Status != "completed")
                obj.CompletedAt = null;
        }
        if (req.Priority is not null) obj.Priority = req.Priority;
        if (req.AssigneeId.HasValue)
        {
            var assigneeExists = await _db.Contacts.AnyAsync(x => x.Id == req.AssigneeId.Value);
            if (!assigneeExists)
                throw new KeyNotFoundException("Contact assigné introuvable.");
            obj.AssigneeId = req.AssigneeId.Value;
        }
        if (req.DueDate.HasValue) obj.DueDate = NormalizeDate(req.DueDate);
        obj.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return ToDetails(obj);
    }

    public async Task DeleteAsync(Guid id, Guid currentUserId, bool isAdmin)
    {
        var obj = await _db.Objectives.FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Objectif introuvable.");
        if (!isAdmin && obj.CreatedBy != currentUserId)
            throw new UnauthorizedAccessException("Vous ne pouvez supprimer que vos objectifs ou être administrateur.");
        _db.Objectives.Remove(obj);
        await _db.SaveChangesAsync();
    }
    private static ObjectiveDetails ToDetails(Objective o)
        => new(
            o.Id,
            o.Title,
            o.Description,
            o.Status,
            o.Priority,
            o.AssigneeId,
            o.CreatedBy,
            o.DueDate,
            o.CreatedAt,
            o.UpdatedAt,
            o.CompletedAt);
    private static DateTime? NormalizeDate(DateTime? value)
    {
        if (!value.HasValue) return null;
        var dt = value.Value;
        if (dt.Kind == DateTimeKind.Utc) return dt;
        if (dt.Kind == DateTimeKind.Local) return dt.ToUniversalTime();
        return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
    }
}

