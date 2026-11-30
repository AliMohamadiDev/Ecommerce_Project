using InventoryManagement.Application.Contracts.Inventory;
using ShopManagement.Domain.OrderAgg;
using ShopManagement.Domain.Services;

namespace ShopManagement.Infrastructure.InventoryAcl
{
    public class ShopInventoryAcl : IShopInventoryAcl
    {
        private readonly IInventoryApplication _inventoryApplication;

        public ShopInventoryAcl(IInventoryApplication inventoryApplication)
        {
            _inventoryApplication = inventoryApplication;
        }

        public bool ReduceFromInventory(List<OrderItem> items)
        {
            var command = items
                .GroupBy(orderItem => new { orderItem.ProductId, orderItem.OrderId })
                .Select(group => new ReduceInventory(
                    group.Key.ProductId,
                    group.Sum(x => (long)x.Count),
                    "خرید مشتری",
                    group.Key.OrderId))
                .ToList();

            return _inventoryApplication.Reduce(command).IsSucceeded;
        }
    }
}