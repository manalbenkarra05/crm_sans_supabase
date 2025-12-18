namespace VigorCrm.Application.Auth;

public record SignUpRequest(string Email, string Password, string? FirstName, string? LastName);
public record SignInRequest(string Email, string Password);
public record AuthResponse(string Token, UserDto User);

public record UserDto(Guid Id, string Email, string? FirstName, string? LastName, bool IsActive, string[] Roles);
