namespace VigorCrm.Application.Activity;

public record ActivityLogDto(Guid Id, DateTime OccurredAt, Guid UserId, string Action, string Entity, string EntityId, string? MetadataJson);

public record ActivityQuery(string? Entity, string? EntityId, Guid? UserId, DateTime? From, DateTime? To);
