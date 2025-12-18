namespace VigorCrm.Application.Groups;

public record GroupListItem(
    Guid Id, string Name, string? Description, string Visibility,
    Guid CreatedBy, DateTime CreatedAt, int MembersCount);

public record GroupDetails(
    Guid Id, string Name, string? Description, string Visibility,
    Guid CreatedBy, DateTime CreatedAt, DateTime UpdatedAt, Guid? ParentGroupId);

public record CreateGroupRequest(
    string Name, string? Description, string Visibility, Guid? ParentGroupId);

public record UpdateGroupRequest(
    string? Name, string? Description, string? Visibility, Guid? ParentGroupId);

// --- AJOUTS POUR LA GESTION DES MEMBRES ---
public record AddMemberRequest(
    Guid UserId, string RoleInGroup);   // ex: "owner", "member", "viewer"

public record PatchMemberRoleRequest(
    string RoleInGroup);
