using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PayLink.Modules.AccountsWallet.Infrastructure.Persistence;

public sealed class AccountsWalletDbContextFactory : IDesignTimeDbContextFactory<AccountsWalletDbContext>
{
    public AccountsWalletDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__PayLink")
            ?? "Server=localhost,1433;Database=PayLink;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True";

        return new AccountsWalletDbContext(
            new DbContextOptionsBuilder<AccountsWalletDbContext>()
                .UseSqlServer(connectionString)
                .Options);
    }
}
