using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace VigorCrm.Infrastructure.Security;

public sealed class JwtTokenFactory
{
    private readonly string _issuer;
    private readonly string _key;
    private readonly int _accessMinutes;

    public JwtTokenFactory(IConfiguration cfg)
    {
        _issuer = cfg["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer missing");
        _key = cfg["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key missing");
        _accessMinutes = int.TryParse(cfg["Jwt:AccessTokenMinutes"], out var m) ? m : 120;
    }

    public (string token, DateTime expiresAt) CreateToken(Guid userId, string email, IEnumerable<string> roles)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_accessMinutes);

        var claims = new List<Claim>
        {
            new("sub", userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key)),
            SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: _issuer,
            audience: _issuer,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: creds);

        var token = new JwtSecurityTokenHandler().WriteToken(jwt);
        return (token, expires);
    }
}
