using EntityFrameworkCore.Locking.Abstractions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace EntityFrameworkCore.Locking.Internal;

internal sealed class LockingOptionsExtension(ILockingProvider? provider) : IDbContextOptionsExtension
{
    public DbContextOptionsExtensionInfo Info => new ExtensionInfo(this);

    public void ApplyServices(IServiceCollection services)
    {
        services.AddSingleton(serviceProvider =>
            provider ?? LockingProviders.GetProvider(serviceProvider.GetServices<IDatabaseProvider>().Single().Name)
        );
        services.AddSingleton(serviceProvider =>
            serviceProvider.GetRequiredService<ILockingProvider>().RowLockGenerator
        );
        services.AddSingleton(serviceProvider =>
            serviceProvider.GetRequiredService<ILockingProvider>().ExceptionTranslator
        );

        // EF Core applies replacements after all extensions have registered their services.
        // Retain the original registrations so the decorator can resolve the provider factory.
        services.AddSingleton(new ProviderQuerySqlGeneratorFactory(services));
    }

    public void Validate(IDbContextOptions options)
    {
        LockingProviders.GetConfiguredProvider(options);

        var coreOptions = options.FindExtension<CoreOptionsExtension>();
        if (coreOptions?.InternalServiceProvider is not null)
            throw new LockingConfigurationException("Locking cannot be combined with UseInternalServiceProvider.");

        ValidateServiceReplacement(options, typeof(LockingQuerySqlGeneratorFactory));
    }

    internal static void ValidateServiceReplacement(IDbContextOptions options, Type? expectedReplacement)
    {
        var replacements = options.FindExtension<CoreOptionsExtension>()?.ReplacedServices;
        if (
            replacements?.Any(replacement =>
                replacement.Key.Item1 == typeof(IQuerySqlGeneratorFactory)
                && (replacement.Key.Item2 is not null || replacement.Value != expectedReplacement)
            ) == true
        )
            throw new LockingConfigurationException(
                "Locking cannot be combined with ReplaceService for IQuerySqlGeneratorFactory."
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
