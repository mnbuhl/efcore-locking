using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.Internal;
using EntityFrameworkCore.Locking.MySql;
using EntityFrameworkCore.Locking.PostgreSQL;
using EntityFrameworkCore.Locking.SqlServer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace EntityFrameworkCore.Locking;

/// <summary>Enables row-level and distributed locking for a supported EF Core provider.</summary>
public static class LockingOptionsBuilderExtensions
{
    /// <summary>Enables locking after the database provider has been configured.</summary>
    /// <exception cref="LockingConfigurationException">A single supported provider is required.</exception>
    public static DbContextOptionsBuilder<TContext> UseLocking<TContext>(
        this DbContextOptionsBuilder<TContext> optionsBuilder
    )
        where TContext : DbContext
    {
        ((DbContextOptionsBuilder)optionsBuilder).UseLocking();
        return optionsBuilder;
    }

    /// <inheritdoc cref="UseLocking{TContext}(DbContextOptionsBuilder{TContext})"/>
    public static DbContextOptionsBuilder UseLocking(this DbContextOptionsBuilder optionsBuilder)
    {
        ArgumentNullException.ThrowIfNull(optionsBuilder);

        if (optionsBuilder.Options.FindExtension<LockingOptionsExtension>() is not null)
            return optionsBuilder;

        var databaseProviders = optionsBuilder
            .Options.Extensions.Where(extension => extension.Info.IsDatabaseProvider)
            .ToArray();
        if (databaseProviders is not [var databaseProvider])
            throw new LockingConfigurationException(
                "Configure a single database provider with UseNpgsql(), UseMySql(), or UseSqlServer() before calling UseLocking()."
            );

        var providerAssembly = databaseProvider.GetType().Assembly.GetName().Name;
        ILockingProvider provider = providerAssembly switch
        {
            "Npgsql.EntityFrameworkCore.PostgreSQL" => new PostgresLockingProvider(),
            "Microting.EntityFrameworkCore.MySql" => new MySqlLockingProvider(),
            "Microsoft.EntityFrameworkCore.SqlServer" => new SqlServerLockingProvider(),
            _ => throw new LockingConfigurationException(
                $"The EF Core provider '{providerAssembly}' is not supported by EntityFrameworkCore.Locking."
            ),
        };

        ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(
            new LockingOptionsExtension(provider)
        );
        optionsBuilder.AddInterceptors(new LockingValidationInterceptor(), new DistributedLockCleanupInterceptor());
        return optionsBuilder;
    }
}
