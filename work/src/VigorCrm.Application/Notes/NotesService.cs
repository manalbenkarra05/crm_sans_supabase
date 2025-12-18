using Microsoft.EntityFrameworkCore;
using VigorCrm.Infrastructure.Persistence;
using VigorCrm.Domain.Entities;

namespace VigorCrm.Application.Notes;

public interface INotesService
{
    Task<IEnumerable<NoteDto>> ListAsync(string? search, Guid? relatedUserId, Guid? relatedGroupId, Guid? relatedInteractionId, int limit = 100);
    Task<NoteDto?> GetAsync(Guid id);
    Task<NoteDto> CreateAsync(Guid currentUserId, CreateNoteRequest req);
    Task<NoteDto> UpdateAsync(Guid id, UpdateNoteRequest req);
    Task DeleteAsync(Guid id);
}

public class NotesService : INotesService
{
    private readonly CrmDbContext _db;
    public NotesService(CrmDbContext db) { _db = db; }

    public async Task<IEnumerable<NoteDto>> ListAsync(string? search, Guid? relatedUserId, Guid? relatedGroupId, Guid? relatedInteractionId, int limit = 100)
    {
        var q = _db.Notes.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(n => n.Title.Contains(search) || (n.Content ?? "").Contains(search));
        if (relatedUserId.HasValue) q = q.Where(n => n.RelatedUserId == relatedUserId);
        if (relatedGroupId.HasValue) q = q.Where(n => n.RelatedGroupId == relatedGroupId);
        if (relatedInteractionId.HasValue) q = q.Where(n => n.RelatedInteractionId == relatedInteractionId);

        return await q.OrderByDescending(n => n.CreatedAt).Take(limit)
            .Select(n => new NoteDto(n.Id, n.Title, n.Content, n.CreatedBy, n.RelatedUserId, n.RelatedGroupId, n.RelatedInteractionId, n.CreatedAt, n.UpdatedAt))
            .ToListAsync();
    }

    public async Task<NoteDto?> GetAsync(Guid id)
        => await _db.Notes.Where(n => n.Id == id)
            .Select(n => new NoteDto(n.Id, n.Title, n.Content, n.CreatedBy, n.RelatedUserId, n.RelatedGroupId, n.RelatedInteractionId, n.CreatedAt, n.UpdatedAt))
            .FirstOrDefaultAsync();

    public async Task<NoteDto> CreateAsync(Guid currentUserId, CreateNoteRequest req)
    {
        var n = new Note
        {
            Title = req.Title,
            Content = req.Content,
            CreatedBy = currentUserId,
            RelatedUserId = req.RelatedUserId,
            RelatedGroupId = req.RelatedGroupId,
            RelatedInteractionId = req.RelatedInteractionId
        };
        _db.Notes.Add(n);
        await _db.SaveChangesAsync();
        return (await GetAsync(n.Id))!;
    }

    public async Task<NoteDto> UpdateAsync(Guid id, UpdateNoteRequest req)
    {
        var n = await _db.Notes.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException("Note introuvable.");
        if (req.Title is not null) n.Title = req.Title;
        if (req.Content is not null) n.Content = req.Content;
        if (req.RelatedUserId.HasValue) n.RelatedUserId = req.RelatedUserId;
        if (req.RelatedGroupId.HasValue) n.RelatedGroupId = req.RelatedGroupId;
        if (req.RelatedInteractionId.HasValue) n.RelatedInteractionId = req.RelatedInteractionId;
        n.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (await GetAsync(id))!;
    }

    public async Task DeleteAsync(Guid id)
    {
        var n = await _db.Notes.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException("Note introuvable.");
        _db.Notes.Remove(n);
        await _db.SaveChangesAsync();
    }
}
