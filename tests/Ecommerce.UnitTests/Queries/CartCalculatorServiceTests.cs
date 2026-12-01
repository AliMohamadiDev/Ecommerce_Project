using _0_Framework.Application;
using DiscountManagement.Domain.CustomerDiscountAgg;
using DiscountManagement.Infrastructure.EFCore;
using InventoryManagement.Domain.InventoryAgg;
using InventoryManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;
using Moq;
using ShopManagement.Application.Contracts.Order;
using ShopManagement.Domain.ProductAgg;
using ShopManagement.Infrastructure.EFCore;
using _01_LampshadeQuery.Query;
using Xunit;

namespace Ecommerce.UnitTests.Queries;

public class CartCalculatorServiceTests
{
    [Fact]
    public void ComputeCart_UsesServerOwnedProductPriceNamePictureAndDiscount()
    {
        using var shop = new ShopContext(new DbContextOptionsBuilder<ShopContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var inventoryContext = new InventoryContext(new DbContextOptionsBuilder<InventoryContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var discounts = new DiscountContext(new DbContextOptionsBuilder<DiscountContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var product = new Product("Trusted name", "P-100", "Short", "Description", "trusted.png",
            "alt", "title", 1, "trusted-slug", "keys", "meta");
        shop.Products.Add(product);
        shop.SaveChanges();

        var inventory = new Inventory(product.Id, 50);
        inventory.Increase(10, 7, "seed");
        inventoryContext.Inventory.Add(inventory);
        inventoryContext.SaveChanges();

        discounts.CustomerDiscounts.Add(new CustomerDiscount(
            product.Id, 15, DateTime.Now.AddDays(-1), DateTime.Now.AddDays(1), "promotion"));
        discounts.SaveChanges();

        var auth = new Mock<IAuthHelper>();
        auth.Setup(x => x.CurrentAccountRole()).Returns("2");
        var calculator = new CartCalculatorService(discounts, auth.Object, inventoryContext, shop);

        var cart = calculator.ComputeCart(new List<CartItem>
        {
            new()
            {
                Id = product.Id,
                Count = 2,
                Name = "Client supplied name",
                Picture = "attacker.png",
                UnitPrice = 0.01,
                DiscountRate = 99
            }
        });

        var item = Assert.Single(cart.Items);
        Assert.Equal("Trusted name", item.Name);
        Assert.Equal("trusted.png", item.Picture);
        Assert.Equal(50, item.UnitPrice);
        Assert.Equal(2, item.Count);
        Assert.Equal(100, item.TotalItemPrice);
        Assert.Equal(15, item.DiscountRate);
        Assert.Equal(15, item.DiscountAmount);
        Assert.Equal(85, item.ItemPayAmount);
        Assert.True(item.IsInStock);
        Assert.Equal(85, cart.PayAmount);
    }

    [Fact]
    public void ComputeCart_GroupsDuplicateProductLinesAndChecksCombinedQuantity()
    {
        using var shop = new ShopContext(new DbContextOptionsBuilder<ShopContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var inventoryContext = new InventoryContext(new DbContextOptionsBuilder<InventoryContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var discounts = new DiscountContext(new DbContextOptionsBuilder<DiscountContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var product = new Product("Product", "P-1", "", "", "p.png", "", "", 1, "product", "", "");
        shop.Products.Add(product);
        shop.SaveChanges();
        var inventory = new Inventory(product.Id, 10);
        inventory.Increase(4, 1, "seed");
        inventoryContext.Inventory.Add(inventory);
        inventoryContext.SaveChanges();

        var auth = new Mock<IAuthHelper>();
        auth.Setup(x => x.CurrentAccountRole()).Returns("2");
        var calculator = new CartCalculatorService(discounts, auth.Object, inventoryContext, shop);

        var cart = calculator.ComputeCart(new List<CartItem>
        {
            new() { Id = product.Id, Count = 2 },
            new() { Id = product.Id, Count = 3 }
        });

        var item = Assert.Single(cart.Items);
        Assert.Equal(5, item.Count);
        Assert.False(item.IsInStock);
    }

    [Fact]
    public void ComputeCart_RejectsInvalidOrExcessiveQuantities()
    {
        using var shop = new ShopContext(new DbContextOptionsBuilder<ShopContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var inventoryContext = new InventoryContext(new DbContextOptionsBuilder<InventoryContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        using var discounts = new DiscountContext(new DbContextOptionsBuilder<DiscountContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var auth = new Mock<IAuthHelper>();
        var calculator = new CartCalculatorService(discounts, auth.Object, inventoryContext, shop);

        Assert.Throws<ArgumentException>(() => calculator.ComputeCart(new List<CartItem>
        {
            new() { Id = 0, Count = 1 }
        }));
        Assert.Throws<ArgumentException>(() => calculator.ComputeCart(new List<CartItem>
        {
            new() { Id = 9, Count = 100 }
        }));
        Assert.Empty(calculator.ComputeCart(new List<CartItem>()).Items);
    }
}