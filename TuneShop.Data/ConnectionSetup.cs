using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace TuneShop.Data
{
    // What a person types to say where the PostgreSQL server is.
    public record ConnectionDetails(string Host, int Port, string Database, string Username, string Password);

    // The first-run side of the database connection: build the connection string, check that it works
    // (creating the empty database when the server has none yet) and save it for the next start.
    public static class ConnectionSetup
    {
        public const string SettingName = "ConnectionStrings:TuneShop";

        public static bool IsConfigured =>
            LocalSettings.Load().GetConnectionString("TuneShop") is { Length: > 0 };

        public static string BuildConnectionString(ConnectionDetails details)
        {
            return new NpgsqlConnectionStringBuilder
            {
                Host = details.Host.Trim(),
                Port = details.Port,
                Database = details.Database.Trim(),
                Username = details.Username.Trim(),
                Password = details.Password
            }.ConnectionString;
        }

        // Connects; when only the database is missing, creates it. Throws what Npgsql throws when the server cannot be used.
        public static void Verify(ConnectionDetails details)
        {
            if (!Regex.IsMatch(details.Database.Trim(), "^[A-Za-z0-9_]{1,60}$"))
                throw new ArgumentException("The database name may only have letters, digits and underscores.");

            try
            {
                using var connection = new NpgsqlConnection(BuildConnectionString(details));
                connection.Open();
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.InvalidCatalogName)
            {
                // The server is fine, it just has no database of this name yet: make it through the always-present "postgres" one.
                using var admin = new NpgsqlConnection(BuildConnectionString(details with { Database = "postgres" }));
                admin.Open();
                using var create = admin.CreateCommand();
                create.CommandText = $"CREATE DATABASE \"{details.Database.Trim()}\"";
                create.ExecuteNonQuery();
            }
        }

        public static void Save(ConnectionDetails details) =>
            LocalSettings.Save(SettingName, BuildConnectionString(details));
    }
}
