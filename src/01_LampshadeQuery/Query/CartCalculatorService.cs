using _0_Framework.Application;
using _0_Framework.Infrastructure;
using _01_LampshadeQuery.Contracts;
using DiscountManagement.Infrastructure.EFCore;
using InventoryManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Application.Contracts.Order;
using ShopManagement.Infrastructure.EFCore;

namespace _01_LampshadeQuery.Query;

public class CartCalculatorService : ICartCalculatorService
{
    private const int MaximumQuantityPerProduct = 99;

    private readonly IAuthHelper _authHelper;
    private readonly DiscountContext _discountContext;
    private readonly InventoryContext _inventoryContext;
    private readonly ShopContext _shopContext;

    public CartCalculatorService(
        DiscountContext discountContext,
        IAuthHelper authHelper,
        InventoryContext inventoryContext,
        ShopContext shopContext)
    {
        _discountContext = discountContext;
        _authHelper = authHelper;
        _inventoryContext = inventoryContext;
        _shopContext = shopContext;
    }

    public Cart ComputeCart(List<CartItem> cartItems)
    {
        var cart = new Cart();
        if (cartItems is null || cartItems.Count == 0)
            return cart;

        if (cartItems.Any(x => x is null || x.Id <= 0 || x.Count <= 0))
            throw new ArgumentException("سبد خرید دارای شناسه محصول یا تعداد نامعتبر است.", nameof(cartItems));

        var requestedItems = cartItems
            .GroupBy(x => x.Id)
            .Select(group => new
            {
                ProductId = group.Key,
                Count = group.Sum(x => (long)x.Count)
            })
            .ToList();

        if (requestedItems.Any(x => x.Count > MaximumQuantityPerProduct))
            throw new ArgumentException("تعداد درخواستی یک محصول از حد مجاز بیشتر است.", nameof(cartItems));

        var productIds = requestedItems.Select(x => x.ProductId).ToList();
        var products = _shopContext.Products
            .AsNoTracking()
            .Where(x => productIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name, x.Picture })
            .ToDictionary(x => x.Id);

        var inventoryByProduct = _inventoryContext.Inventory
            .AsNoTracking()
            .Include(x => x.Operations)
            .Where(x => productIds.Contains(x.ProductId))
            .ToList()
            .ToDictionary(x => x.ProductId);

        var now = DateTime.Now;
        var isColleague = _authHelper.CurrentAccountRole() == Roles.ColleagueUser;

        Dictionary<long, int> discountsByProduct;
        if (isColleague)
        {
            discountsByProduct = _discountContext.ColleagueDiscounts
                .AsNoTracking()
                .Where(x => !x.IsRemoved && productIds.Contains(x.ProductId))
                .GroupBy(x => x.ProductId)
                .Select(x => new { ProductId = x.Key, Rate = x.Max(y => y.DiscountRate) })
                .ToList()
                .ToDictionary(x => x.ProductId, x => x.Rate);
        }
        else
        {
            discountsByProduct = _discountContext.CustomerDiscounts
                .AsNoTracking()
                .Where(x => x.StartDate <= now && x.EndDate > now && productIds.Contains(x.ProductId))
                .GroupBy(x => x.ProductId)
                .Select(x => new { ProductId = x.Key, Rate = x.Max(y => y.DiscountRate) })
                .ToList()
                .ToDictionary(x => x.ProductId, x => x.Rate);
        }

        foreach (var requested in requestedItems)
        {
            if (!products.TryGetValue(requested.ProductId, out var product))
                continue;

            inventoryByProduct.TryGetValue(requested.ProductId, out var inventory);
            var unitPrice = inventory?.UnitPrice ?? 0d;
            var discountRate = discountsByProduct.TryGetValue(requested.ProductId, out var rate) ? rate : 0;
            discountRate = Math.Clamp(discountRate, 0, 100);

            var item = new CartItem
            {
                Id = product.Id,
                Name = product.Name,
                Picture = product.Picture,
                Count = checked((int)requested.Count),
                UnitPrice = unitPrice,
                IsInStock = inventory is not null &&
                            inventory.CalculateCurrentCount() >= requested.Count,
                DiscountRate = discountRate
            };

            item.CalculateTotalItemPrice();
            item.DiscountAmount = item.TotalItemPrice * discountRate / 100d;
            item.ItemPayAmount = item.TotalItemPrice - item.DiscountAmount;
            cart.Add(item);
        }

        return cart;
    }
}
