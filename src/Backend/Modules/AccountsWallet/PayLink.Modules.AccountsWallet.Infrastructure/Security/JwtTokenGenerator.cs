using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PayLink.BuildingBlocks.Application.Contracts.Time;
using PayLink.Modules.AccountsWallet.Application.Abstractions;
using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Security;

public sealed class JwtTokenGenerator(
    IOptions<JwtOptions> options,
    IDateTimeProvider dateTimeProvider) : IJwtTokenGenerator
{
    public (string AccessToken, DateTimeOffset ExpiresAtUtc) GenerateToken(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);

        var jwt = options.Value;
        var nowUtc = dateTimeProvider.UtcNow;
        var expiresAtUtc = nowUtc.AddMinutes(jwt.ExpirationMinutes > 0 ? jwt.ExpirationMinutes : 60);

        var keyBytes = Encoding.UTF8.GetBytes(jwt.SigningKey);
        var credentials = new SigningCredentials(new SymmetricSecurityKey(keyBytes), SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.AccountId.ToString()),
            new(ClaimTypes.NameIdentifier, account.AccountId.ToString()),
            new(JwtRegisteredClaimNames.Email, account.Email),
            new(ClaimTypes.Name, account.FullName),
            new(ClaimTypes.Role, account.Role.ToString()),
            new("role", account.Role.ToString()),
            new("verification_tier", account.VerificationTier.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            notBefore: nowUtc.UtcDateTime,
            expires: expiresAtUtc.UtcDateTime,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }
}
