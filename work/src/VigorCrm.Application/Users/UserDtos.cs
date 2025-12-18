namespace VigorCrm.Application.Users;

public record CreateUserRequest(string Email, string Password, string? FirstName, string? LastName, string? Phone, bool IsActive = true, string[]? Roles = null);
public record UpdateUserRequest(string? FirstName, string? LastName, string? Phone, bool? IsActive);
public record PatchUserStatusRequest(bool IsActive);

public record PagedResult<T>(IEnumerable<T> Items, int Total, int Page, int PageSize);

public record UserDetailsDto(Guid Id, string Email, string? FirstName, string? LastName, string? Phone, bool IsActive, string[] Roles, DateTime CreatedAt);
