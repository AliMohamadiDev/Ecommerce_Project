using _01_LampshadeQuery.Contracts.Inventory;
using InventoryManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Infrastructure.EFCore;

namespace _01_LampshadeQuery.Query;

public class InventoryQuery : IInventoryQuery
{
    private readonly InventoryContext _inventoryContext;
    private readonly ShopContext _shopContext;

    public InventoryQuery(InventoryContext inventoryContext, ShopContext shopContext)
    {
        _inventoryContext = inventoryContext;
        _shopContext = shopContext;
    }

    public StockStatus CheckStock(IsInStock command)
    {
        if (command is null || command.ProductId <= 0 || command.Count <= 0)
            return new StockStatus { IsStock = false };

        var inventory = _inventoryContext.Inventory
            .AsNoTracking()
            .Include(x => x.Operations)
            .FirstOrDefault(x => x.ProductId == command.ProductId);

        if (inventory is null || inventory.CalculateCurrentCount() < command.Count)
        {
            var product = _shopContext.Products
                .AsNoTracking()
                .Where(x => x.Id == command.ProductId)
                .Select(x => new { x.Id, x.Name })
                .FirstOrDefault();

            return new StockStatus
            {
                IsStock = false,
                ProductName = product?.Name
            };
        }

        return new StockStatus { IsStock = true };
    }
}