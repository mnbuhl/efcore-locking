using EntityFrameworkCore.Locking.Abstractions;
using EntityFrameworkCore.Locking.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.DependencyInjection;

namespace EntityFrameworkCore.Locking;

/// <summary>Enables row-level and distributed locking for a supported EF Core provider.</summary>
public static class LockingOptionsBuilderExtensions
{
    /// <summary>Returns whether locking is enabled on the context.</summary>
    public static bool IsLockingEnabled(this DatabaseFacade database)
    {
        ArgumentNullException.ThrowIfNull(database);

        return ((IInfrastructure<IServiceProvider>)database).Instance.GetService<ILockingProvider>() is not null;
    }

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

        LockingProviders.GetConfiguredProvider(optionsBuilder.Options);
        ConfigureLocking(optionsBuilder);
        return optionsBuilder;
    }

    internal static void ConfigureLocking(DbContextOptionsBuilder optionsBuilder, ILockingProvider? provider = null)
    {
        if (optionsBuilder.Options.FindExtension<LockingOptionsExtension>() is not null)
            return;

        LockingOptionsExtension.ValidateServiceReplacement(optionsBuilder.Options, expectedReplacement: null);
        ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(
            new LockingOptionsExtension(provider)
        );
        optionsBuilder.ReplaceService<IQuerySqlGeneratorFactory, LockingQuerySqlGeneratorFactory>();
        optionsBuilder.AddInterceptors(new LockingValidationInterceptor(), new DistributedLockCleanupInterceptor());
    }
}
