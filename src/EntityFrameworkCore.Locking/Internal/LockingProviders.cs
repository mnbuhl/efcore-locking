using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.MySql;
using EntityFrameworkCore.Locking.PostgreSQL;
using EntityFrameworkCore.Locking.SqlServer;

namespace EntityFrameworkCore.Locking.Internal;

internal static class LockingProviders
{
    private static readonly ILockingProvider Postgres = new PostgresLockingProvider();
    private static readonly ILockingProvider MySql = new MySqlLockingProvider();
    private static readonly ILockingProvider SqlServer = new SqlServerLockingProvider();

    public static ILockingProvider? Find(string? providerName) =>
        providerName switch
        {
            "Npgsql.EntityFrameworkCore.PostgreSQL" => Postgres,
            "Microting.EntityFrameworkCore.MySql" or "MySql.EntityFrameworkCore" => MySql,
            "Microsoft.EntityFrameworkCore.SqlServer" => SqlServer,
            _ => null,
        };
}
