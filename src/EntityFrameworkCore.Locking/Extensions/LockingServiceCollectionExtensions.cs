using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EntityFrameworkCore.Locking;

/// <summary>Registers locking for EF Core contexts configured through dependency injection.</summary>
public static class LockingServiceCollectionExtensions
{
    /// <summary>
    /// Enables row-level and distributed locking on the existing registration for
    /// <typeparamref name="TContext"/>. This can be called before or after registering the context.
    /// </summary>
    /// <typeparam name="TContext">The EF Core context to configure.</typeparam>
    /// <param name="services">The service collection containing the context registration.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddEntityFrameworkCoreLocking<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.ConfigureDbContext<TContext>(options =>
            LockingOptionsBuilderExtensions.ConfigureLocking(options)
        );
    }
}
