namespace VigorCrm.Application.Notes;

public record NoteDto(Guid Id, string Title, string? Content, Guid CreatedBy,
                      Guid? RelatedUserId, Guid? RelatedGroupId, Guid? RelatedInteractionId,
                      DateTime CreatedAt, DateTime UpdatedAt);

public record CreateNoteRequest(string Title, string? Content, Guid? RelatedUserId, Guid? RelatedGroupId, Guid? RelatedInteractionId);
public record UpdateNoteRequest(string? Title, string? Content, Guid? RelatedUserId, Guid? RelatedGroupId, Guid? RelatedInteractionId);
