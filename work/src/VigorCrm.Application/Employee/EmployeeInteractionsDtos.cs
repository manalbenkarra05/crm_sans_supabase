namespace VigorCrm.Application.Employee;

// Notifications
public record MyNotificationDto(Guid Id, string Title, string Body, bool IsRead, DateTime CreatedAt);

// Meetings (groupes façon Telegram)
public record CreateMeetingGroupRequest(string Name, string? Description, string Visibility, Guid[]? UserIds = null, Guid[]? ContactIds = null); // public|private
public record MeetingGroupDto(Guid GroupId, string Name, string? Description, string Visibility, Guid OwnerId, DateTime CreatedAt);
public record AddMemberToGroupRequest(Guid? UserId, Guid? ContactId);
public record RemoveMemberFromGroupRequest(Guid UserId);

// Thread "meeting" (Interaction + Messages)
public record EnsureMeetingThreadResponse(Guid InteractionId);
public record PostMessageRequest(string Body, string? Subject, Guid? ReplyToMessageId = null);
public record MessageDto(
    Guid Id, 
    Guid SenderId, 
    string? SenderFirstName, 
    string? SenderLastName, 
    string? SenderEmail,
    string? Subject, 
    string Body, 
    DateTime CreatedAt, 
    int ReadCount, 
    int TotalRecipients, 
    bool IsAdmin = false,
    Guid? ReplyToMessageId = null,
    string? ReplyToMessageBody = null
);
public record MarkSeenRequest(Guid MessageId);
public record MessageViewerDto(Guid UserId, string Email, string? FirstName, string? LastName, DateTime SeenAt);

// Appels & Emails (journalisation rapide)
// Peut accepter soit un ContactId soit un UserId
public record LogCallRequest(
    Guid? WithUserId,      // Si c'est un utilisateur
    Guid? WithContactId,   // Si c'est un contact
    string? Subject, 
    string? Notes, 
    DateTime? OccurredAt
);

public record LogEmailRequest(
    Guid? ToUserId,        // Si c'est un utilisateur
    Guid? ToContactId,     // Si c'est un contact
    string Subject, 
    string Body, 
    DateTime? OccurredAt
);

// Externe (chat)
public record StartExternalChatRequest(Guid ExternalUserId, string Channel); // web|whatsapp|email...
public record SendChatMessageRequest(Guid SessionId, string Text);
public record ChatMessageDto(Guid Id, Guid SessionId, string SenderType, Guid? SenderId, string Text, DateTime CreatedAt);
