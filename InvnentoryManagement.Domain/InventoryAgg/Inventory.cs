using _0_Framework.Domain;

namespace InventoryManagement.Domain.InventoryAgg;

public class Inventory : EntityBase
{
    public long ProductId { get; private set; }
    public double UnitPrice { get; private set; }
    public bool InStock { get; private set; }
    public List<InventoryOperation> Operations { get; private set; }

    protected Inventory()
    {
        Operations = new List<InventoryOperation>();
    }

    public Inventory(long productId, double unitPrice)
    {
        ProductId = productId;
        UnitPrice = unitPrice;
        InStock = false;
        Operations = new List<InventoryOperation>();
    }
    
    public void Edit(long productId, double unitPrice)
    {
        ProductId = productId;
        UnitPrice = unitPrice;
    }

    public long CalculateCurrentCount()
    {
        var plus = Operations.Where(x => x.Operation).Sum(x => x.Count);
        var minus = Operations.Where(x => !x.Operation).Sum(x => x.Count);
        return plus - minus;
    }

    public void Increase(long count, long operatorId, string description)
    {
        if (count <= 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Inventory quantity must be positive.");

        var currentCount = CalculateCurrentCount() + count;
        var operation = new InventoryOperation(true, count, operatorId, currentCount, description, 0, Id);
        Operations.Add(operation);
        InStock = currentCount > 0;
    }

    public void Reduce(long count, long operatorId, string description, long orderId)
    {
        if (count <= 0)
            throw new ArgumentOutOfRangeException(nameof(count), "Inventory quantity must be positive.");

        var availableCount = CalculateCurrentCount();
        if (availableCount < count)
            throw new InvalidOperationException("Insufficient inventory.");

        var currentCount = availableCount - count;
        var operation = new InventoryOperation(false, count, operatorId, currentCount, description, orderId, Id);
        Operations.Add(operation);
        InStock = currentCount > 0;
    }
}