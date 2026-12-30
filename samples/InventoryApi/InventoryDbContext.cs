using Microsoft.EntityFrameworkCore;

namespace InventoryApi;

public class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<Product>().Property(product => product.Price).HasPrecision(18, 2);
}
