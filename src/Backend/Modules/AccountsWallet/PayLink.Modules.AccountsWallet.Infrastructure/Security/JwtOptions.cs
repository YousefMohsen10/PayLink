namespace PayLink.Modules.AccountsWallet.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "PayLink";
    public string Audience { get; set; } = "PayLink.Clients";
    public string SigningKey { get; set; } = "PayLink-Development-Only-Signing-Key-Change-In-Env-32Bytes!";
    public int ExpirationMinutes { get; set; } = 60;
}
