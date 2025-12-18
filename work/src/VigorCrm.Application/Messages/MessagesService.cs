using Microsoft.EntityFrameworkCore;
using VigorCrm.Application.Common;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Messages;

public interface IMessagesService
{
    Task<PagedResult<MessageListItem>> ListAsync(Guid? interactionId, Guid? participantId, string? search, int page, int pageSize);
    Task<MessageDetails?> GetAsync(Guid id);
    Task<MessageDetails> CreateAsync(Guid currentUserId, CreateMessageRequest req);
    Task<MessageDetails> UpdateReceiptAsync(Guid messageId, Guid recipientId, string status);
    Task DeleteAsync(Guid id);
}

public class MessagesService : IMessagesService
{
    private readonly CrmDbContext _db;
    public MessagesService(CrmDbContext db) { _db = db; }

    public async Task<PagedResult<MessageListItem>> ListAsync(Guid? interactionId, Guid? participantId, string? search, int page, int pageSize)
    {
        var q = _db.Messages
            .Include(m => m.Receipts)
                .ThenInclude(r => r.Recipient)
            .Include(m => m.Sender)
            .AsQueryable();

        if (interactionId.HasValue)
            q = q.Where(m => m.InteractionId == interactionId.Value);

        if (participantId.HasValue)
            q = q.Where(m => (m.AuthorId == participantId.Value || m.SenderId == participantId.Value) || m.Receipts.Any(r => r.RecipientId == participantId.Value));

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(m => (m.Subject ?? "").Contains(search) || m.Body.Contains(search));

        var total = await q.CountAsync();

        var items = await q
            .Include(m => m.Author)
            .Include(m => m.Sender)
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(m => new
            {
                Message = m,
                Recipients = m.Receipts.Select(r => new
                {
                    r.Recipient.Email,
                    Status = r.SeenAt != null
                        ? "read"
                        : (r.DeliveredAt != null ? "delivered" : "sent")
                }).ToArray()
            })
            .ToListAsync();

        var projected = items.Select(x => new MessageListItem(
            x.Message.Id,
            x.Message.Subject,
            x.Message.Body,
            x.Message.AuthorId ?? x.Message.SenderId,
            x.Message.Author != null ? x.Message.Author.Email : (x.Message.Sender != null ? x.Message.Sender.Email : null),
            x.Message.InteractionId,
            x.Message.CreatedAt,
            x.Recipients.Select(r => r.Email).ToArray(),
            x.Recipients.Select(r => r.Status).ToArray()
        )).ToList();

        return new PagedResult<MessageListItem>(projected, total, page, pageSize);
    }

    public async Task<MessageDetails?> GetAsync(Guid id)
    {
        var m = await _db.Messages
            .Include(x => x.Receipts).ThenInclude(r => r.Recipient)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (m is null) return null;

        return new MessageDetails(
            m.Id, m.Subject, m.Body, m.AuthorId ?? m.SenderId, m.InteractionId,
            m.CreatedAt,
            m.Receipts.Select(r => new ReceiptDto(
                r.RecipientId,
                r.Recipient.Email,
                r.SeenAt != null ? "read" : (r.DeliveredAt != null ? "delivered" : "sent"),
                r.SeenAt ?? r.DeliveredAt)).ToArray());
    }

    public async Task<MessageDetails> CreateAsync(Guid currentUserId, CreateMessageRequest req)
    {
        // --- Garde-fou LOCK ---
        if (req.InteractionId.HasValue)
        {
            var it = await _db.Interactions.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == req.InteractionId.Value)
                ?? throw new KeyNotFoundException("Interaction introuvable.");

            if (it.IsLocked)
                throw new InvalidOperationException("Cette conversation est verrouillée par un administrateur.");

            if (it.GroupId.HasValue)
            {
                var grp = await _db.AppGroups.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == it.GroupId.Value);
                if (grp is not null && grp.IsLocked)
                    throw new InvalidOperationException("Le groupe est verrouillé par un administrateur.");
            }
        }

        var msg = new Message
        {
            AuthorId = currentUserId, // Utiliser AuthorId qui correspond à author_id dans la base
            InteractionId = req.InteractionId,
            Subject = req.Subject,
            Body = req.Body,
            CreatedAt = DateTime.UtcNow
        };

        _db.Messages.Add(msg);
        await _db.SaveChangesAsync();

        // Créer les reçus (recipients sont des GUID d’utilisateurs)
        if (req.Recipients is { Length: > 0 })
        {
            var uids = req.Recipients.Select(Guid.Parse).ToArray();
            var users = await _db.AppUsers.Where(u => uids.Contains(u.Id)).ToListAsync();

            foreach (var u in users)
            {
                _db.MessageReceipts.Add(new MessageReceipt
                {
                    MessageId = msg.Id,
                    RecipientId = u.Id,
                    DeliveredAt = DateTime.UtcNow
                });
            }
            await _db.SaveChangesAsync();
        }

        return (await GetAsync(msg.Id))!;
    }

    public async Task<MessageDetails> UpdateReceiptAsync(Guid messageId, Guid recipientId, string status)
    {
        var r = await _db.MessageReceipts
            .Include(x => x.Message)
            .FirstOrDefaultAsync(x => x.MessageId == messageId && x.RecipientId == recipientId)
            ?? throw new KeyNotFoundException("Reçu introuvable.");

        var now = DateTime.UtcNow;
        switch (status?.Trim().ToLowerInvariant())
        {
            case "read":
                r.SeenAt = now;
                if (r.DeliveredAt == null) r.DeliveredAt = now;
                break;
            case "delivered":
                r.DeliveredAt = now;
                break;
            case "sent":
            case null:
                r.DeliveredAt = r.DeliveredAt ?? now;
                r.SeenAt = null;
                break;
            default:
                throw new ArgumentException("Statut invalide. Utilisez sent|delivered|read.", nameof(status));
        }
        await _db.SaveChangesAsync();

        return (await GetAsync(messageId))!;
    }

    public async Task DeleteAsync(Guid id)
    {
        var m = await _db.Messages.Include(x => x.Receipts).FirstOrDefaultAsync(x => x.Id == id)
            ?? throw new KeyNotFoundException("Message introuvable.");
        _db.MessageReceipts.RemoveRange(m.Receipts);
        _db.Messages.Remove(m);
        await _db.SaveChangesAsync();
    }
}
