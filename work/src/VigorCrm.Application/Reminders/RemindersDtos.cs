namespace VigorCrm.Application.Reminders;

public record ReminderDto(Guid Id, string Title, string? Description, Guid CreatedBy, Guid AssignedTo,
                          Guid? RelatedUserId, Guid? RelatedGroupId, Guid? RelatedInteractionId,
                          DateTime DueAt, string Status, DateTime CreatedAt, DateTime UpdatedAt);

public record CreateReminderRequest(string Title, string? Description, Guid AssignedTo, DateTime DueAt,
                                    Guid? RelatedUserId, Guid? RelatedGroupId, Guid? RelatedInteractionId);

public record UpdateReminderRequest(string? Title, string? Description, Guid? AssignedTo, DateTime? DueAt,
                                    Guid? RelatedUserId, Guid? RelatedGroupId, Guid? RelatedInteractionId, string? Status);

public record PatchReminderStatusRequest(string Status); // pending|done|canceled
