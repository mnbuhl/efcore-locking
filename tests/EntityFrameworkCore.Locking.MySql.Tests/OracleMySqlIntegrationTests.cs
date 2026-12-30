using AwesomeAssertions;
using EntityFrameworkCore.Locking.MySql.Tests.Fixtures;
using EntityFrameworkCore.Locking.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EntityFrameworkCore.Locking.MySql.Tests;

[Collection("MySql")]
public class OracleMySqlIntegrationTests(MySqlFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AddEntityFrameworkCoreLocking_WhenRegisteredInEitherOrder_ShouldEnableRowAndDistributedLocks(
        bool registerLockingFirst
    )
    {
        var sqlCapture = new SqlCapture();
        var services = new ServiceCollection();
        if (registerLockingFirst)
            services.AddEntityFrameworkCoreLocking<TestDbContext>();

        services.AddDbContext<TestDbContext>(options =>
            options.UseMySQL(fixture.ConnectionString).AddInterceptors(sqlCapture)
        );

        if (!registerLockingFirst)
            services.AddEntityFrameworkCoreLocking<TestDbContext>();

        await using var provider = services.BuildServiceProvider(validateScopes: true);
        await using var ownerScope = provider.CreateAsyncScope();
        var owner = ownerScope.ServiceProvider.GetRequiredService<TestDbContext>();
        owner.Database.IsLockingEnabled().Should().BeTrue();
        owner.Database.SupportsDistributedLocks().Should().BeTrue();

        await using var contenderScope = provider.CreateAsyncScope();
        var contender = contenderScope.ServiceProvider.GetRequiredService<TestDbContext>();
        await using var advisoryLock = await owner.Database.AcquireDistributedLockAsync(
            $"oracle-di-lock:{registerLockingFirst}"
        );
        (await contender.Database.TryAcquireDistributedLockAsync($"oracle-di-lock:{registerLockingFirst}"))
            .Should()
            .BeNull();

        await owner.Database.EnsureCreatedAsync();
        var product = new Product
        {
            Name = "Oracle provider lock",
            Category = new Category { Name = "Oracle provider" },
        };
        owner.Products.Add(product);
        await owner.SaveChangesAsync();

        await using var ownerTransaction = await owner.Database.BeginTransactionAsync();
        var locked = await owner.Products.Where(p => p.Id == product.Id).ForUpdate().SingleAsync();
        locked.Id.Should().Be(product.Id);
        sqlCapture.LastCommand.Should().Contain("FOR UPDATE");

        await using var contenderTransaction = await contender.Database.BeginTransactionAsync();
        var query = contender.Products.Where(p => p.Id == product.Id);
        (await query.ForUpdate(LockBehavior.SkipLocked).ToListAsync()).Should().BeEmpty();
        sqlCapture.LastCommand.Should().Contain("FOR UPDATE SKIP LOCKED");

        Func<Task> loadWithoutWaiting = () => query.ForUpdate(LockBehavior.NoWait).ToListAsync();
        var failure = await loadWithoutWaiting.Should().ThrowExactlyAsync<LockTimeoutException>();
        failure.Which.InnerException.Should().BeOfType<global::MySql.Data.MySqlClient.MySqlException>();
    }

    [Fact]
    public async Task AcquireDistributedLockAsync_WhenSameKeyIsHeld_ShouldTimeoutUntilReleased()
    {
        await using var owner = CreateContext();
        await using var contender = CreateContext();
        const string key = "oracle-provider-advisory-lock";

        await using (await owner.Database.AcquireDistributedLockAsync(key))
        {
            (await contender.Database.TryAcquireDistributedLockAsync(key)).Should().BeNull();

            Func<Task> acquire = () => contender.Database.AcquireDistributedLockAsync(key, TimeSpan.FromSeconds(1));
            await acquire.Should().ThrowExactlyAsync<LockTimeoutException>();
        }

        await using var acquired = await contender.Database.TryAcquireDistributedLockAsync(key);
        acquired.Should().NotBeNull();
    }

    private TestDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TestDbContext>().UseMySQL(fixture.ConnectionString).UseLocking().Options);
}
