using PayLink.Modules.AccountsWallet.Domain.Entities;

namespace PayLink.Modules.AccountsWallet.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}

public interface IJwtTokenGenerator
{
    (string AccessToken, DateTimeOffset ExpiresAtUtc) GenerateToken(Account account);
}
