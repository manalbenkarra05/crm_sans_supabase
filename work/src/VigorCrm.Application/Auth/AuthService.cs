using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using VigorCrm.Application.Auth;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Persistence;

namespace VigorCrm.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> SignUpAsync(SignUpRequest req);
    Task<AuthResponse> SignInAsync(SignInRequest req);
}

public class AuthService : IAuthService
{
    private readonly CrmDbContext _db;
    private readonly IConfiguration _cfg;

    public AuthService(CrmDbContext db, IConfiguration cfg)
    {
        _db = db; _cfg = cfg;
    }

    public async Task<AuthResponse> SignUpAsync(SignUpRequest req)
    {
        if (await _db.AppUsers.AnyAsync(x => x.Email == req.Email))
            throw new InvalidOperationException("Email déjà utilisé.");

        var user = new AppUser
        {
            Email = req.Email,
            FirstName = req.FirstName,
            LastName = req.LastName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password)
        };

        // Assign 'external' role by default for public sign-ups
        var roleName = "external";
        var role = await _db.AppRoles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role == null) throw new InvalidOperationException($"Role '{roleName}' not found.");

        _db.AppUsers.Add(user);
        _db.UserRoles.Add(new UserRole { User = user, Role = role });

        await _db.SaveChangesAsync();

        return new AuthResponse(GenerateJwt(user, new[] { roleName }), ToDto(user, new[] { roleName }));
    }

    public async Task<AuthResponse> SignInAsync(SignInRequest req)
    {
        var user = await _db.AppUsers.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .SingleOrDefaultAsync(u => u.Email == req.Email && u.IsActive);

        if (user is null)
            throw new UnauthorizedAccessException("Identifiants invalides.");

        if (string.IsNullOrWhiteSpace(user.PasswordHash))
            throw new UnauthorizedAccessException("Compte invalide : mot de passe non défini.");

        // Trim the hash in case there's whitespace from the database
        var passwordHash = user.PasswordHash.Trim();
        
        if (!BCrypt.Net.BCrypt.Verify(req.Password, passwordHash))
            throw new UnauthorizedAccessException("Identifiants invalides.");

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToArray();
        return new AuthResponse(GenerateJwt(user, roles), ToDto(user, roles));
    }

    private string GenerateJwt(AppUser user, string[] roles)
    {
        var key = _cfg["Jwt:Key"]!;
        var issuer = _cfg["Jwt:Issuer"]!;
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var creds = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(issuer, issuer, claims, expires: DateTime.UtcNow.AddDays(7), signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static UserDto ToDto(AppUser u, string[] roles)
        => new(u.Id, u.Email, u.FirstName, u.LastName, u.IsActive, roles);
}
