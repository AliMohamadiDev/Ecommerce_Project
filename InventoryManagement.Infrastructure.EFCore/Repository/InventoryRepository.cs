using _0_Framework.Application;
using _0_Framework.Infrastructure;
using AccountManagement.Infrastructure.EFCore;
using InventoryManagement.Application.Contracts.Inventory;
using InventoryManagement.Domain.InventoryAgg;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Infrastructure.EFCore;

namespace InventoryManagement.Infrastructure.EFCore.Repository;

public class InventoryRepository : RepositoryBase<long, Inventory>, IInventoryRepository
{
    private readonly ShopContext _shopContext;
    private readonly AccountContext _accountContext;
    private readonly InventoryContext _inventoryContext;

    public InventoryRepository(InventoryContext inventoryContext, ShopContext shopContext, AccountContext accountContext)
        : base(inventoryContext)
    {
        _shopContext = shopContext;
        _accountContext = accountContext;
        _inventoryContext = inventoryContext;
    }

    public EditInventory GetDetails(long id)
    {
        return _inventoryContext.Inventory
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new EditInventory
            {
                Id = x.Id,
                ProductId = x.ProductId,
                UnitPrice = x.UnitPrice
            })
            .FirstOrDefault()!;
    }

    public Inventory GetBy(long productId)
        => _inventoryContext.Inventory
            .Include(x => x.Operations)
            .FirstOrDefault(x => x.ProductId == productId)!;

    public List<InventoryViewModel> Search(InventorySearchModel searchModel)
    {
        searchModel ??= new InventorySearchModel();

        // CalculateCurrentCount is domain logic and cannot be translated to SQL.
        var inventories = _inventoryContext.Inventory
            .AsNoTracking()
            .Include(x => x.Operations)
            .ToList();

        var query = inventories.AsEnumerable();

        if (searchModel.ProductId > 0)
            query = query.Where(x => x.ProductId == searchModel.ProductId);

        if (searchModel.InStock)
            query = query.Where(x => !x.InStock);

        var rows = query
            .OrderByDescending(x => x.Id)
            .Take(100)
            .Select(x => new InventoryViewModel
            {
                Id = x.Id,
                UnitPrice = x.UnitPrice,
                InStock = x.InStock,
                ProductId = x.ProductId,
                CurrentCount = x.CalculateCurrentCount(),
                CreationDate = x.CreationDate.ToFarsi()
            })
            .ToList();

        var productIds = rows.Select(x => x.ProductId).Distinct().ToList();
        var products = _shopContext.Products
            .AsNoTracking()
            .Where(x => productIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToDictionary(x => x.Id, x => x.Name);

        foreach (var row in rows)
            row.Product = products.TryGetValue(row.ProductId, out var name) ? name : "محصول حذف‌شده";

        return rows;
    }

    public List<InventoryOperationViewModel> GetOperationLog(long inventoryId)
    {
        var inventory = _inventoryContext.Inventory
            .AsNoTracking()
            .Include(x => x.Operations)
            .FirstOrDefault(x => x.Id == inventoryId);

        if (inventory is null)
            return new List<InventoryOperationViewModel>();

        var operations = inventory.Operations
            .OrderByDescending(x => x.Id)
            .Take(500)
            .Select(x => new InventoryOperationViewModel
            {
                Id = x.Id,
                Count = x.Count,
                CurrentCount = x.CurrentCount,
                Description = x.Description,
                Operation = x.Operation,
                OperationDate = x.OperationDate.ToFarsi(),
                OperatorId = x.OperatorId,
                OrderId = x.OrderId
            })
            .ToList();

        var operatorIds = operations.Select(x => x.OperatorId).Distinct().ToList();
        var accounts = _accountContext.Accounts
            .AsNoTracking()
            .Where(x => operatorIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Fullname })
            .ToDictionary(x => x.Id, x => x.Fullname);

        foreach (var operation in operations)
            operation.Operator = accounts.TryGetValue(operation.OperatorId, out var name) ? name : "سیستم";

        return operations;
    }
}
