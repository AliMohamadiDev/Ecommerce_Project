using InventoryManagement.Domain.InventoryAgg;
using Xunit;

namespace Ecommerce.UnitTests.Domain;

public class InventoryTests
{
    [Fact]
    public void IncreaseAndReduce_KeepCurrentCountAndStockFlagConsistent()
    {
        var inventory = new Inventory(12, 125.5);

        inventory.Increase(10, 4, "initial stock");
        Assert.Equal(10, inventory.CalculateCurrentCount());
        Assert.True(inventory.InStock);

        inventory.Reduce(4, 9, "order", 1001);
        Assert.Equal(6, inventory.CalculateCurrentCount());
        Assert.True(inventory.InStock);

        inventory.Reduce(6, 9, "last items", 1002);
        Assert.Equal(0, inventory.CalculateCurrentCount());
        Assert.False(inventory.InStock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Increase_RejectsNonPositiveQuantities(long count)
    {
        var inventory = new Inventory(12, 100);

        Assert.Throws<ArgumentOutOfRangeException>(() => inventory.Increase(count, 1, "invalid"));
        Assert.Empty(inventory.Operations);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Reduce_RejectsNonPositiveQuantities(long count)
    {
        var inventory = new Inventory(12, 100);
        inventory.Increase(5, 1, "seed");

        Assert.Throws<ArgumentOutOfRangeException>(() => inventory.Reduce(count, 1, "invalid", 1));
        Assert.Equal(5, inventory.CalculateCurrentCount());
    }

    [Fact]
    public void Reduce_WhenStockIsInsufficient_DoesNotAppendOperation()
    {
        var inventory = new Inventory(12, 100);
        inventory.Increase(3, 1, "seed");

        Assert.Throws<InvalidOperationException>(() => inventory.Reduce(4, 1, "too much", 9));

        Assert.Equal(3, inventory.CalculateCurrentCount());
        Assert.Single(inventory.Operations);
    }
}