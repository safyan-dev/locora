using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Locora.Merchant.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by <c>dotnet ef</c> so migrations can be created without
/// booting the API host. The connection string is only needed to resolve the provider.
/// </summary>
public sealed class MerchantDbContextFactory : IDesignTimeDbContextFactory<MerchantDbContext>
{
    public MerchantDbContext CreateDbContext(string[] args)
    {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        string connectionString =
            configuration.GetConnectionString("MerchantDb")
            ?? "Host=localhost;Port=5434;Database=locora_merchant;Username=locora_merchant_svc;Password=locora_dev_password";

        DbContextOptionsBuilder<MerchantDbContext> options = new DbContextOptionsBuilder<MerchantDbContext>()
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(MerchantDbContext).Assembly.FullName));

        return new MerchantDbContext(options.Options);
    }
}
