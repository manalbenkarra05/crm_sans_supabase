using Microsoft.EntityFrameworkCore;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Admin;

public interface IAdminNotificationsService
{
    Task<NotificationDto> SendAsync(Guid senderAdminId, SendNotificationRequest req);
    Task<NotificationDto[]> ListForUserAsync(Guid userId, bool unreadOnly);
    Task MarkReadAsync(Guid userId, Guid notificationId);
}

public class AdminNotificationsService : IAdminNotificationsService
{
    private readonly CrmDbContext _db;
    public AdminNotificationsService(CrmDbContext db) { _db = db; }

    public async Task<NotificationDto> SendAsync(Guid senderAdminId, SendNotificationRequest req)
    {
        var exists = await _db.AppUsers.AnyAsync(u => u.Id == req.RecipientId && u.IsActive);
        if (!exists) throw new KeyNotFoundException("Destinataire introuvable.");

        var n = new Notification
        {
            RecipientId = req.RecipientId,
            SenderId = senderAdminId,
            Title = req.Title,
            Body = req.Body
        };
        _db.Notifications.Add(n);
        await _db.SaveChangesAsync();
        return new NotificationDto(n.Id, n.RecipientId, n.SenderId, n.Title, n.Body, n.IsRead, n.CreatedAt);
    }

    public async Task<NotificationDto[]> ListForUserAsync(Guid userId, bool unreadOnly)
    {
        var q = _db.Notifications.AsNoTracking().Where(n => n.RecipientId == userId);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        var items = await q.OrderByDescending(n => n.CreatedAt).ToListAsync();
        return items.Select(n => new NotificationDto(n.Id, n.RecipientId, n.SenderId, n.Title, n.Body, n.IsRead, n.CreatedAt)).ToArray();
    }

    public async Task MarkReadAsync(Guid userId, Guid notificationId)
    {
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == notificationId && x.RecipientId == userId)
            ?? throw new KeyNotFoundException("Notification introuvable.");
        if (!n.IsRead)
        {
            n.IsRead = true;
            await _db.SaveChangesAsync();
        }
    }
}
