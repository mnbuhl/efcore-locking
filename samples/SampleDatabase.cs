using EntityFrameworkCore.Locking;
using Microsoft.EntityFrameworkCore;

namespace LockingSamples;

internal enum SampleProvider
{
    PostgreSql,
    MySql,
    SqlServer,
}

internal static class SampleDatabase
{
    public static SampleProvider ParseProvider(string? name) =>
        name?.ToLowerInvariant() switch
        {
            null or "postgresql" => SampleProvider.PostgreSql,
            "mysql" => SampleProvider.MySql,
            "sqlserver" => SampleProvider.SqlServer,
            _ => throw new ArgumentException("Set DATABASE_PROVIDER to PostgreSQL, MySql, or SqlServer."),
        };

    public static void Configure(
        DbContextOptionsBuilder options,
        SampleProvider provider,
        string database,
        string? connectionString
    )
    {
        switch (provider)
        {
            case SampleProvider.PostgreSql:
                options.UseNpgsql(
                    connectionString ?? $"Host=localhost;Database={database};Username=postgres;Password=postgres"
                );
                break;
            case SampleProvider.MySql:
                options.UseMySql(
                    connectionString ?? $"Server=localhost;Database={database};User=root;Password=mysql",
                    new MySqlServerVersion(new Version(8, 0, 0))
                );
                break;
            case SampleProvider.SqlServer:
                options.UseSqlServer(
                    connectionString
                        ?? $"Server=localhost;Database={database};User Id=sa;Password=LockingSample123!;TrustServerCertificate=true"
                );
                break;
        }

        options.UseLocking();
    }
}
