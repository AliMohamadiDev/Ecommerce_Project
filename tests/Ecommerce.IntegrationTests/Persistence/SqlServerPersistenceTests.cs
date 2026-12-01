using Ecommerce.IntegrationTests.Infrastructure;
using InventoryManagement.Domain.InventoryAgg;
using InventoryManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Domain.OrderAgg;
using ShopManagement.Infrastructure.EFCore;
using Xunit;

namespace Ecommerce.IntegrationTests.Persistence;

public sealed class SqlServerPersistenceTests : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public SqlServerPersistenceTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task InventoryContext_PersistsOperationsAndRehydratesDomainAggregate()
    {
        await using var database = await _fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<InventoryContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;

        await using (var context = new InventoryContext(options))
        {
            await context.Database.EnsureCreatedAsync();

            var inventory = new Inventory(101, 125.75);
            inventory.Increase(8, 7, "initial stock");
            inventory.Reduce(3, 9, "test order", 4001);

            context.Inventory.Add(inventory);
            await context.SaveChangesAsync();
        }

        await using (var verification = new InventoryContext(options))
        {
            var persisted = await verification.Inventory
                .Include(x => x.Operations)
                .SingleAsync(x => x.ProductId == 101);

            Assert.Equal(5, persisted.CalculateCurrentCount());
            Assert.Equal(2, persisted.Operations.Count);
            Assert.Contains(persisted.Operations, operation => operation.OrderId == 4001 && !operation.Operation);
        }
    }

    [Fact]
    public async Task ShopContext_PersistsOrderPaymentAuthorityAndItems()
    {
        await using var database = await _fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<ShopContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;

        await using (var context = new ShopContext(options))
        {
            await context.Database.EnsureCreatedAsync();

            var order = new Order(42, 1, 200, 20, 180);
            order.SetPaymentAuthority("authority-for-order");
            order.AddItem(new OrderItem(101, 2, 100, 10));

            context.Orders.Add(order);
            await context.SaveChangesAsync();
        }

        await using (var verification = new ShopContext(options))
        {
            var persisted = await verification.Orders
                .Include(x => x.Items)
                .SingleAsync(x => x.AccountId == 42);

            Assert.Equal("authority-for-order", persisted.PaymentAuthority);
            Assert.Equal(1, persisted.PaymentMethod);
            Assert.Single(persisted.Items);
            Assert.Equal(101, persisted.Items[0].ProductId);
            Assert.Equal(2, persisted.Items[0].Count);
        }
    }
}