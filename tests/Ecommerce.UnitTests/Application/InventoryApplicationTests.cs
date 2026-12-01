using _0_Framework.Application;
using InventoryManagement.Application;
using InventoryManagement.Application.Contracts.Inventory;
using InventoryManagement.Domain.InventoryAgg;
using Moq;
using Xunit;

namespace Ecommerce.UnitTests.Application;

public class InventoryApplicationTests
{
    [Fact]
    public void Reduce_WhenOneProductIsInsufficient_DoesNotMutateEarlierProducts()
    {
        var first = new Inventory(101, 10);
        first.Increase(10, 1, "seed");

        var second = new Inventory(202, 10);
        second.Increase(1, 1, "seed");

        var byProduct = new Dictionary<long, Inventory>
        {
            [101] = first,
            [202] = second
        };

        var repository = new Mock<IInventoryRepository>();
        repository.Setup(x => x.GetBy(It.IsAny<long>()))
            .Returns((long productId) => byProduct.TryGetValue(productId, out var item) ? item : null);

        var auth = new Mock<IAuthHelper>();
        auth.Setup(x => x.CurrentAccountId()).Returns(99);
        var app = new InventoryApplication(repository.Object, auth.Object);

        var result = app.Reduce(new List<ReduceInventory>
        {
            new(101, 2, "order line 1", 5001),
            new(202, 5, "order line 2", 5001)
        });

        Assert.False(result.IsSucceeded);
        Assert.Equal(10, first.CalculateCurrentCount());
        Assert.Equal(1, second.CalculateCurrentCount());
        Assert.Single(first.Operations);
        Assert.Single(second.Operations);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void Reduce_ReplayingSameOrderReductionDoesNotReduceStockTwice()
    {
        var inventory = new Inventory(101, 10);
        inventory.Increase(10, 1, "seed");
        inventory.Reduce(3, 99, "first callback", 5001);

        var repository = new Mock<IInventoryRepository>();
        repository.Setup(x => x.GetBy(101)).Returns(inventory);
        var app = new InventoryApplication(repository.Object, Mock.Of<IAuthHelper>());

        var result = app.Reduce(new List<ReduceInventory>
        {
            new(101, 3, "replayed callback", 5001)
        });

        Assert.True(result.IsSucceeded);
        Assert.Equal(7, inventory.CalculateCurrentCount());
        Assert.Equal(2, inventory.Operations.Count);
        repository.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public void Reduce_WithNonPositiveQuantityFailsBeforeReadingInventory()
    {
        var repository = new Mock<IInventoryRepository>();
        var app = new InventoryApplication(repository.Object, Mock.Of<IAuthHelper>());

        var result = app.Reduce(new List<ReduceInventory>
        {
            new(101, 0, "invalid", 5001)
        });

        Assert.False(result.IsSucceeded);
        repository.Verify(x => x.GetBy(It.IsAny<long>()), Times.Never);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }
}