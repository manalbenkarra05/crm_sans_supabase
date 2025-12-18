namespace VigorCrm.Application.Auth.Dtos;

public record AuthUserDto(Guid Id, string Email, string FirstName, string LastName, string[] Roles);
