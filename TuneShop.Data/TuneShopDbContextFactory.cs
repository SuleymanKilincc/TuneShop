using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace TuneShop.Data
{
    // Creates the context. The connection string holds the database password, so it is read
    // from .NET user secrets, which live outside the project folder and never reach GitHub.
    public class TuneShopDbContextFactory : IDesignTimeDbContextFactory<TuneShopDbContext>
    {
        private const string ConnectionName = "TuneShop";

        // Used by the application.
        public static TuneShopDbContext Create()
        {
            string connection = FindConnectionString()
                ?? throw new InvalidOperationException(
                    $"No database connection is set. Run: dotnet user-secrets set \"ConnectionStrings:{ConnectionName}\" \"<connection string>\" --project TuneShop.Data");

            return Build(connection);
        }

        // Used by the dotnet-ef tool. Writing a migration needs no connection, so none is required here.
        public TuneShopDbContext CreateDbContext(string[] args)
        {
            return Build(FindConnectionString());
        }

        private static string? FindConnectionString()
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .AddUserSecrets<TuneShopDbContextFactory>()
                .Build();

            return configuration.GetConnectionString(ConnectionName);
        }

        private static TuneShopDbContext Build(string? connection)
        {
            DbContextOptions<TuneShopDbContext> options = new DbContextOptionsBuilder<TuneShopDbContext>()
                .UseNpgsql(connection)
                .Options;

            return new TuneShopDbContext(options);
        }
    }
}
