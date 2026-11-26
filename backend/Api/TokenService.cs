using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using UrbanMart.Domain;

namespace UrbanMart.Api;

public sealed class TokenService(SymmetricSecurityKey key, string issuer, string audience)
{
    public string Issue(User user, DateTimeOffset now)
    {
        var claims = new[]
        {
            new Claim("sub", user.Id.ToString(CultureInfo.InvariantCulture)),
            new Claim("email", user.Email),
            new Claim("role", "Customer")
        };
        var grantedRoles = user.Roles.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(role => role is "Buyer" or "Approver" or "AccountingAdmin")
            .Select(role => new Claim("role", role));
        var token = new JwtSecurityToken(issuer, audience, claims.Concat(grantedRoles), now.UtcDateTime,
            now.AddHours(1).UtcDateTime, new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
