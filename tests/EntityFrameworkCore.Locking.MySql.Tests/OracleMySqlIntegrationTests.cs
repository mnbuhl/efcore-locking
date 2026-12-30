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
        Assert.Equal(product.Id, locked.Id);

        await using var contender = CreateContext();
        await using var contenderTransaction = await contender.Database.BeginTransactionAsync();
        var query = contender.Products.Where(p => p.Id == product.Id);
        Assert.Empty(await query.ForUpdate(LockBehavior.SkipLocked).ToListAsync());
        var exception = await Assert.ThrowsAsync<LockTimeoutException>(() =>
            query.ForUpdate(LockBehavior.NoWait).ToListAsync()
        );
        Assert.IsType<global::MySql.Data.MySqlClient.MySqlException>(exception.InnerException);
    }

    [Fact]
    public async Task AcquireDistributedLockAsync_WhenSameKeyIsHeld_ShouldTimeoutUntilReleased()
    {
        await using var owner = CreateContext();
        await using var contender = CreateContext();
        const string key = "oracle-provider-advisory-lock";

        await using (await owner.Database.AcquireDistributedLockAsync(key))
        {
            Assert.Null(await contender.Database.TryAcquireDistributedLockAsync(key));
            await Assert.ThrowsAsync<LockTimeoutException>(() =>
                contender.Database.AcquireDistributedLockAsync(key, TimeSpan.FromSeconds(1))
            );
        }

        await using var acquired = await contender.Database.TryAcquireDistributedLockAsync(key);
        Assert.NotNull(acquired);
    }

    private TestDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TestDbContext>().UseMySQL(fixture.ConnectionString).UseLocking().Options);
}
