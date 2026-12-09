using System.Data.Common;

using Npgsql;
using Data.Interfaces;
using UriCredentialParser;
using UriCredentialParser.Enums;

namespace Data;

public sealed class DbConnectionFactory() :
    IDbConnectionFactory
{
    private readonly string _connectionString = ResolveConnectionString();

    public DbConnection CreateConnection() => new NpgsqlConnection(_connectionString);

    private static string ResolveConnectionString()
    {
        var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (string.IsNullOrWhiteSpace(databaseUrl))
        {
            throw new InvalidOperationException(
                "DATABASE_URL is required and must be a PostgreSQL URL.");
        }

        if (!databaseUrl.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !databaseUrl.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "DATABASE_URL must use the postgres:// or postgresql:// scheme.");
        }

        return CredentialsParser.Parse(databaseUrl)
            .ToNpgsqlConnectionString(
                pooling: true,
                sslMode: PostgresSSLMode.Prefer);
    }
}
