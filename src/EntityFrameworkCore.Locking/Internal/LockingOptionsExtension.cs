using EntityFrameworkCore.Locking.Abstractions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace EntityFrameworkCore.Locking.Internal;

internal sealed class LockingOptionsExtension : IDbContextOptionsExtension
{
    private readonly ILockingProvider _provider;

    public LockingOptionsExtension(ILockingProvider provider)
    {
        _provider = provider;
    }

    public DbContextOptionsExtensionInfo Info => new ExtensionInfo(this);

    public void ApplyServices(IServiceCollection services)
    {
        services.AddSingleton(_provider);
        services.AddSingleton(_provider.RowLockGenerator);
        services.AddSingleton(_provider.ExceptionTranslator);

        var descriptor = services.LastOrDefault(service => service.ServiceType == typeof(IQuerySqlGeneratorFactory));
        if (descriptor is null)
            throw new LockingConfigurationException(
                "The EF Core provider did not register a relational SQL generator."
            );

        services[services.IndexOf(descriptor)] = ServiceDescriptor.Describe(
            descriptor.ServiceType,
            serviceProvider => DecorateQuerySqlGenerator(serviceProvider, descriptor),
            descriptor.Lifetime
        );
    }

    private LockingQuerySqlGeneratorFactory DecorateQuerySqlGenerator(
        IServiceProvider services,
        ServiceDescriptor descriptor
    )
    {
        var providerFactory =
            descriptor.ImplementationInstance
            ?? descriptor.ImplementationFactory?.Invoke(services)
            ?? ActivatorUtilities.CreateInstance(services, descriptor.ImplementationType!);
        return new LockingQuerySqlGeneratorFactory(
            (IQuerySqlGeneratorFactory)providerFactory,
            services.GetRequiredService<QuerySqlGeneratorDependencies>(),
            services.GetRequiredService<RelationalCommandBuilderDependencies>(),
            _provider.RowLockGenerator
        );
    }

    public void Validate(IDbContextOptions options)
    {
        var coreOptions = options.FindExtension<CoreOptionsExtension>();
        if (coreOptions?.InternalServiceProvider is not null)
            throw new LockingConfigurationException("UseLocking cannot be combined with UseInternalServiceProvider.");

        if (
            coreOptions?.ReplacedServices?.Keys.Any(service => service.Item1 == typeof(IQuerySqlGeneratorFactory))
            == true
        )
            throw new LockingConfigurationException(
                "UseLocking cannot be combined with ReplaceService for IQuerySqlGeneratorFactory."
            );
    }

    private sealed class ExtensionInfo : DbContextOptionsExtensionInfo
    {
        public ExtensionInfo(IDbContextOptionsExtension extension)
            : base(extension) { }

        public override bool IsDatabaseProvider => false;
        public override string LogFragment => "EntityFrameworkCore.Locking";

        public override bool ShouldUseSameServiceProvider(DbContextOptionsExtensionInfo other) =>
            other is ExtensionInfo;

        public override int GetServiceProviderHashCode() => 0;

        public override void PopulateDebugInfo(IDictionary<string, string> debugInfo) =>
            debugInfo["EntityFrameworkCore.Locking:Enabled"] = "true";
    }
}
