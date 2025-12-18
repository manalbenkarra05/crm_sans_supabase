namespace VigorCrm.Application.Admin;

public record SendNotificationRequest(Guid RecipientId, string Title, string Body);
public record NotificationDto(Guid Id, Guid RecipientId, Guid SenderId, string Title, string Body, bool IsRead, DateTime CreatedAt);
