namespace VigorCrm.Application.Messages;

public record MessageListItem(
    Guid Id, string? Subject, string Body, Guid? SenderId, string? SenderEmail,
    Guid? InteractionId, DateTime CreatedAt, string[] Recipients, string[] Statuses);

public record MessageDetails(
    Guid Id,
    string? Subject,
    string Body,
    Guid? SenderId,
    Guid? InteractionId,
    DateTime? CreatedAt,
    ReceiptDto[] Receipts);

public record ReceiptDto(Guid RecipientId, string RecipientEmail, string Status, DateTime? UpdatedAt);

public record CreateMessageRequest(
    string Body, string[] Recipients, string? Subject = null, Guid? InteractionId = null);

public record UpdateMessageStatusRequest(string Status); // delivered|read
