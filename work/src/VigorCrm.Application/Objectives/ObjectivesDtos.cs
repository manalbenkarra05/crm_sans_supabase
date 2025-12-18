namespace VigorCrm.Application.Objectives;

public record ObjectiveListItem(
    Guid Id,
    string Title,
    string? Description,
    string Status,
    string Priority,
    Guid? AssigneeId,
    Guid CreatedBy,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? CompletedAt,
    string? AssigneeEmail,
    string? AssigneeFirstName,
    string? AssigneeLastName,
    string CreatorEmail,
    string? CreatorFirstName,
    string? CreatorLastName
);

public record ObjectiveDetails(
    Guid Id,
    string Title,
    string? Description,
    string Status,
    string Priority,
    Guid? AssigneeId,
    Guid CreatedBy,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? CompletedAt
);

public record CreateObjectiveRequest(
    string Title,
    string? Description,
    string? Status,
    string? Priority,
    Guid? AssigneeId,
    DateTime? DueDate
);

public record UpdateObjectiveRequest(
    string? Title,
    string? Description,
    string? Status,
    string? Priority,
    Guid? AssigneeId,
    DateTime? DueDate
);

