namespace VigorCrm.Application.Profile;

public record UserProfileDto(
    Guid Id,
    string Email,
    string? FirstName,
    string? LastName,
    string? Phone,
    string? JobTitle,
    string? Bio,
    string? DefaultHomeView,
    string? CrmFocus,
    string[] Roles
);

public record UpdateProfileRequest(
    string? FirstName,
    string? LastName,
    string? Phone,
    string? JobTitle,
    string? Bio,
    string? DefaultHomeView,
    string? CrmFocus
);
