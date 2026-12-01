using _0_Framework.Application;
using InventoryManagement.Application.Contracts.Inventory;
using InventoryManagement.Domain.InventoryAgg;

namespace InventoryManagement.Application;

public class InventoryApplication : IInventoryApplication
{
    private readonly IAuthHelper _authHelper;
    private readonly IInventoryRepository _inventoryRepository;

    public InventoryApplication(IInventoryRepository inventoryRepository, IAuthHelper authHelper)
    {
        _inventoryRepository = inventoryRepository;
        _authHelper = authHelper;
    }

    public OperationResult Create(CreateInventory command)
    {
        var result = new OperationResult();
        if (command is null || command.ProductId <= 0 || command.UnitPrice < 0)
            return result.Failed("اطلاعات انبار معتبر نیست.");

        if (_inventoryRepository.Exists(x => x.ProductId == command.ProductId))
            return result.Failed(ApplicationMessages.DuplicatedRecord);

        _inventoryRepository.Create(new Inventory(command.ProductId, command.UnitPrice));
        _inventoryRepository.SaveChanges();
        return result.Succeeded();
    }

    public OperationResult Edit(EditInventory command)
    {
        var result = new OperationResult();
        if (command is null || command.ProductId <= 0 || command.UnitPrice < 0)
            return result.Failed("اطلاعات انبار معتبر نیست.");

        var inventory = _inventoryRepository.Get(command.Id);
        if (inventory is null)
            return result.Failed(ApplicationMessages.RecordNotFound);

        if (_inventoryRepository.Exists(x => x.ProductId == command.ProductId && x.Id != command.Id))
            return result.Failed(ApplicationMessages.DuplicatedRecord);

        inventory.Edit(command.ProductId, command.UnitPrice);
        _inventoryRepository.SaveChanges();
        return result.Succeeded();
    }

    public OperationResult Increase(IncreaseInventory command)
    {
        var result = new OperationResult();
        if (command is null || command.Count <= 0)
            return result.Failed("تعداد باید بیشتر از صفر باشد.");

        var inventory = _inventoryRepository.Get(command.InventoryId);
        if (inventory is null)
            return result.Failed(ApplicationMessages.RecordNotFound);

        inventory.Increase(command.Count, _authHelper.CurrentAccountId(), command.Description ?? string.Empty);
        _inventoryRepository.SaveChanges();
        return result.Succeeded();
    }

    public OperationResult Reduce(List<ReduceInventory> commands)
    {
        var result = new OperationResult();
        if (commands is null || commands.Count == 0)
            return result.Failed(ApplicationMessages.RecordNotFound);

        var operatorId = _authHelper.CurrentAccountId();
        var requested = commands
            .GroupBy(x => new { x.ProductId, x.OrderId })
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.OrderId,
                Count = g.Sum(x => x.Count),
                Description = g.First().Description
            })
            .ToList();

        if (requested.Any(x => x.ProductId <= 0 || x.Count <= 0))
            return result.Failed("شناسه محصول و تعداد باید معتبر باشند.");

        // Load and validate the full batch before mutating any tracked aggregate.
        var inventories = new Dictionary<long, Inventory>();
        foreach (var productId in requested.Select(x => x.ProductId).Distinct())
        {
            var inventory = _inventoryRepository.GetBy(productId);
            if (inventory is null)
                return result.Failed(ApplicationMessages.RecordNotFound);

            inventories.Add(productId, inventory);
        }

        var newReductions = requested
            .Where(item => item.OrderId <= 0 ||
                           !inventories[item.ProductId].Operations.Any(x =>
                               !x.Operation && x.OrderId == item.OrderId))
            .ToList();

        foreach (var productGroup in newReductions.GroupBy(x => x.ProductId))
        {
            var available = inventories[productGroup.Key].CalculateCurrentCount();
            var required = productGroup.Sum(x => x.Count);
            if (required > available)
                return result.Failed("موجودی کافی نیست.");
        }

        // All requested stock is now prevalidated; apply as one batch.
        foreach (var item in newReductions)
        {
            inventories[item.ProductId].Reduce(
                item.Count,
                operatorId,
                item.Description ?? string.Empty,
                item.OrderId);
        }

        _inventoryRepository.SaveChanges();
        return result.Succeeded();
    }

    public OperationResult Reduce(ReduceInventory command)
    {
        var result = new OperationResult();
        if (command is null || command.Count <= 0)
            return result.Failed("تعداد باید بیشتر از صفر باشد.");

        var inventory = _inventoryRepository.Get(command.InventoryId);
        if (inventory is null)
            return result.Failed(ApplicationMessages.RecordNotFound);

        try
        {
            inventory.Reduce(command.Count, _authHelper.CurrentAccountId(), command.Description ?? string.Empty, 0);
        }
        catch (InvalidOperationException)
        {
            return result.Failed("موجودی کافی نیست.");
        }

        _inventoryRepository.SaveChanges();
        return result.Succeeded();
    }

    public EditInventory GetDetails(long id) => _inventoryRepository.GetDetails(id);

    public List<InventoryViewModel> Search(InventorySearchModel searchModel)
        => _inventoryRepository.Search(searchModel);

    public List<InventoryOperationViewModel> GetOperationLog(long inventoryId)
        => _inventoryRepository.GetOperationLog(inventoryId);
}
