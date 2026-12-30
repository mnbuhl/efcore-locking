using AwesomeAssertions;
using EntityFrameworkCore.Locking.MySql.Tests.Fixtures;
using EntityFrameworkCore.Locking.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EntityFrameworkCore.Locking.MySql.Tests;

[Collection("MySql")]
public class OracleMySqlIntegrationTests(MySqlFixture fixture)
{
    [Fact]
    public async Task ForUpdate_WhenRowIsLocked_ShouldSkipOrThrowAccordingToBehavior()
    {
        await using var owner = CreateContext();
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

        await using var contender = CreateContext();
        await using var contenderTransaction = await contender.Database.BeginTransactionAsync();
        var query = contender.Products.Where(p => p.Id == product.Id);
        (await query.ForUpdate(LockBehavior.SkipLocked).ToListAsync()).Should().BeEmpty();

        Func<Task> loadWithoutWaiting = () => query.ForUpdate(LockBehavior.NoWait).ToListAsync();
        var failure = await loadWithoutWaiting.Should().ThrowExactlyAsync<LockTimeoutException>();
        failure.Which.InnerException.Should().BeOfType<global::MySql.Data.MySqlClient.MySqlException>();
    }

    [Fact]
    public async Task AcquireDistributedLockAsync_WithoutUseLocking_ShouldTimeoutUntilReleased()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>().UseMySQL(fixture.ConnectionString).Options;
        await using var owner = new TestDbContext(options);
        await using var contender = new TestDbContext(options);
        owner.Database.SupportsDistributedLocks().Should().BeTrue();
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
