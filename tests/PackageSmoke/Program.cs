using System.Text.Json;
using EntityFrameworkCore.Locking;
using Microsoft.EntityFrameworkCore;

var options = new DbContextOptionsBuilder<LockingContext>();
try
{
    options.UseLocking();
    throw new InvalidOperationException("UseLocking accepted options without a configured provider.");
}
catch (LockingConfigurationException) { }

#if PostgreSQL
options.UseNpgsql("Host=localhost;Database=locking");
string[] expectedPackages = ["Npgsql.EntityFrameworkCore.PostgreSQL", "Npgsql"];
const string expectedSql = "FOR UPDATE";
#elif MySql
options.UseMySql("Server=localhost;Database=locking", new MySqlServerVersion(new Version(8, 0, 36)));
string[] expectedPackages = ["Microting.EntityFrameworkCore.MySql", "MySqlConnector"];
const string expectedSql = "FOR UPDATE";
#elif SqlServer
options.UseSqlServer("Server=localhost;Database=locking");
string[] expectedPackages = ["Microsoft.EntityFrameworkCore.SqlServer", "Microsoft.Data.SqlClient"];
const string expectedSql = "UPDLOCK";
#else
#error Specify LockingProvider as PostgreSQL, MySql, or SqlServer.
#endif

using var context = new LockingContext(options.UseLocking().Options);
var sql = context.Items.ForUpdate().ToQueryString();
if (!sql.Contains(expectedSql, StringComparison.Ordinal))
    throw new InvalidOperationException($"Expected '{expectedSql}' in the generated SQL:{Environment.NewLine}{sql}");

string[] providerPackages =
[
    "Npgsql.EntityFrameworkCore.PostgreSQL",
    "Npgsql",
    "Microting.EntityFrameworkCore.MySql",
    "MySqlConnector",
    "Microsoft.EntityFrameworkCore.SqlServer",
    "Microsoft.Data.SqlClient",
];
var providerReferences = typeof(LockBehavior)
    .Assembly.GetReferencedAssemblies()
    .Select(reference => reference.Name)
    .Intersect(providerPackages)
    .ToArray();
if (providerReferences.Length > 0)
    throw new InvalidOperationException(
        $"Unexpected provider assembly references: {string.Join(", ", providerReferences)}."
    );

var dependenciesFile = Path.ChangeExtension(typeof(LockingContext).Assembly.Location, ".deps.json");
using var dependencies = JsonDocument.Parse(File.ReadAllText(dependenciesFile));
var resolvedPackages = dependencies
    .RootElement.GetProperty("libraries")
    .EnumerateObject()
    .Select(library => library.Name.Split('/')[0]);
var resolvedProviders = resolvedPackages.Intersect(providerPackages).ToHashSet();
if (!resolvedProviders.SetEquals(expectedPackages))
    throw new InvalidOperationException($"Unexpected provider dependencies: {string.Join(", ", resolvedProviders)}.");

internal sealed class LockingContext(DbContextOptions<LockingContext> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();
}

internal sealed class Item
{
    public int Id { get; set; }
}
