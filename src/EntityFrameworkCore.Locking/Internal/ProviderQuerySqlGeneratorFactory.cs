using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.DependencyInjection;

namespace EntityFrameworkCore.Locking.Internal;

internal sealed class ProviderQuerySqlGeneratorFactory(IServiceCollection registrations)
{
    internal IQuerySqlGeneratorFactory Create(IServiceProvider services)
    {
        var descriptor =
            registrations.LastOrDefault(service =>
                service.ServiceType == typeof(IQuerySqlGeneratorFactory) && !service.IsKeyedService
            )
            ?? throw new LockingConfigurationException(
                "The EF Core provider did not register a relational SQL generator."
            );

        return (IQuerySqlGeneratorFactory)(
            descriptor.ImplementationInstance
            ?? descriptor.ImplementationFactory?.Invoke(services)
            ?? ActivatorUtilities.CreateInstance(services, descriptor.ImplementationType!)
        );
    }
}
