namespace VigorCrm.Application.Interactions;

public record InteractionListItem(
    Guid Id, string? Content, string? Subject, Guid? CreatedBy, Guid? GroupId,
    string[] Types, DateTime? CreatedAt, DateTime? UpdatedAt, DateTime? OccurredAt,
    string? CreatorEmail, string? CreatorFirstName, string? CreatorLastName
);

public record ParticipantDto(
    Guid UserId, string Email, string? FirstName, string? LastName, 
    string ParticipantRole, DateTime AddedAt
);

public record InteractionDetails(
    Guid Id, string? Content, string? Subject, Guid? CreatedBy, Guid? GroupId,
    string[] Types, DateTime? CreatedAt, DateTime? UpdatedAt, DateTime? OccurredAt,
    ParticipantDto[] Participants
);

public record CreateInteractionRequest(string? Content, string? Subject, Guid? GroupId, string[]? Types, DateTime? OccurredAt);

// DTOs pour les formulaires selon le type d'interaction
public record CreateCallInteractionRequest(
    Guid? WithUserId,      // Si c'est un utilisateur
    Guid? WithContactId,   // Si c'est un contact
    string? Subject,
    string? Notes,
    DateTime? OccurredAt
);

public record CreateEmailInteractionRequest(
    Guid? ToUserId,        // Si c'est un utilisateur
    Guid? ToContactId,     // Si c'est un contact
    string Subject,
    string Body,
    DateTime? OccurredAt
);

public record CreateMeetingInteractionRequest(
    Guid GroupId,          // Le groupe de réunion
    string? Subject,
    string? Content,
    DateTime? OccurredAt
);

public record UpdateInteractionRequest(string? Content, string? Subject, Guid? GroupId, DateTime? OccurredAt);
public record AddTypeRequest(string Code);
