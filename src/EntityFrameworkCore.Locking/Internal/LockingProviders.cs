using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.MySql;
using EntityFrameworkCore.Locking.PostgreSQL;
using EntityFrameworkCore.Locking.SqlServer;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EntityFrameworkCore.Locking.Internal;

internal static class LockingProviders
{
    private static readonly ILockingProvider Postgres = new PostgresLockingProvider();
    private static readonly ILockingProvider MySql = new MySqlLockingProvider();
    private static readonly ILockingProvider SqlServer = new SqlServerLockingProvider();

    public static ILockingProvider GetConfiguredProvider(IDbContextOptions options)
    {
        var databaseProviders = options.Extensions.Where(extension => extension.Info.IsDatabaseProvider).ToArray();
        if (databaseProviders is not [var databaseProvider])
            throw new LockingConfigurationException(
                "Configure a single database provider with UseNpgsql(), UseMySql(), UseMySQL(), or UseSqlServer() to enable locking."
            );

        return GetProvider(databaseProvider.GetType().Assembly.GetName().Name);
    }

    public static ILockingProvider GetProvider(string? providerName) =>
        Find(providerName)
        ?? throw new LockingConfigurationException(
            $"The EF Core provider '{providerName}' is not supported by EntityFrameworkCore.Locking."
        );

    private static ILockingProvider? Find(string? providerName) =>
        providerName switch
        {
            "Npgsql.EntityFrameworkCore.PostgreSQL" => Postgres,
            "Microting.EntityFrameworkCore.MySql" or "MySql.EntityFrameworkCore" => MySql,
            "Microsoft.EntityFrameworkCore.SqlServer" => SqlServer,
            _ => null,
        };
}
