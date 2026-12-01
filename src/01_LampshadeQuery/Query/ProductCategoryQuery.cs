using _0_Framework.Application;
using _01_LampshadeQuery.Contracts.Product;
using _01_LampshadeQuery.Contracts.ProductCategory;
using DiscountManagement.Infrastructure.EFCore;
using InventoryManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Domain.ProductAgg;
using ShopManagement.Infrastructure.EFCore;

namespace _01_LampshadeQuery.Query;

public class ProductCategoryQuery : IProductCategoryQuery
{
    private readonly ShopContext _shopContext;
    private readonly InventoryContext _inventoryContext;
    private readonly DiscountContext _discountContext;

    public ProductCategoryQuery(ShopContext shopContext, InventoryContext inventoryContext,
        DiscountContext discountContext)
    {
        _shopContext = shopContext;
        _inventoryContext = inventoryContext;
        _discountContext = discountContext;
    }

    public ProductCategoryQueryModel GetProductCategoryWithProductsBy(string slug)
    {
        var inventory = _inventoryContext.Inventory
            .AsNoTracking()
            .Select(x => new { x.ProductId, x.UnitPrice })
            .ToList();

        var discounts = _discountContext.CustomerDiscounts
            .AsNoTracking()
            .Where(x => x.StartDate < DateTime.Now && x.EndDate > DateTime.Now)
            .Select(x => new { x.DiscountRate, x.ProductId, x.EndDate })
            .ToList();

        var category = _shopContext.ProductCategories
            .AsNoTracking()
            .Include(x => x.Products)
            .ThenInclude(x => x.Category)
            .Where(x => x.Slug == slug)
            .Select(x => new ProductCategoryQueryModel
            {
                Id = x.Id,
                Name = x.Name,
                MetaDescription = x.MetaDescription,
                Keywords = x.Keywords,
                Description = x.Description,
                Slug = x.Slug,
                Products = MapProducts(x.Products)
            })
            .FirstOrDefault();

        if (category is null)
            return new ProductCategoryQueryModel { Products = new List<ProductQueryModel>() };

        foreach (var product in category.Products)
        {
            var productInventory = inventory.FirstOrDefault(x => x.ProductId == product.Id);
            if (productInventory is null)
                continue;

            var price = productInventory.UnitPrice;
            product.Price = price.ToMoney()!;

            var discount = discounts.FirstOrDefault(x => x.ProductId == product.Id);
            if (discount is null)
                continue;

            var discountRate = Math.Clamp(discount.DiscountRate, 0, 100);
            product.DiscountRate = discountRate;
            product.HasDiscount = discountRate > 0;
            product.DiscountExpireDate = discount.EndDate.ToDiscountFormat();
            var discountAmount = Math.Round((price * discountRate) / 100d);
            product.PriceWithDiscount = (price - discountAmount).ToMoney();
        }

        return category;
    }

    public List<ProductCategoryQueryModel> GetProductCategories()
    {
        return _shopContext.ProductCategories
            .AsNoTracking()
            .Select(x => new ProductCategoryQueryModel
            {
                Id = x.Id,
                Name = x.Name,
                Picture = x.Picture,
                PictureAlt = x.PictureAlt,
                PictureTitle = x.PictureTitle,
                Slug = x.Slug
            })
            .ToList();
    }

    public List<ProductCategoryQueryModel> GetProductCategoriesWithProducts()
    {
        var inventory = _inventoryContext.Inventory
            .AsNoTracking()
            .Select(x => new { x.ProductId, x.UnitPrice })
            .ToList();

        var discounts = _discountContext.CustomerDiscounts
            .AsNoTracking()
            .Where(x => x.StartDate < DateTime.Now && x.EndDate > DateTime.Now)
            .Select(x => new { x.DiscountRate, x.ProductId })
            .ToList();

        var categories = _shopContext.ProductCategories
            .AsNoTracking()
            .Include(x => x.Products)
            .ThenInclude(x => x.Category)
            .Select(x => new ProductCategoryQueryModel
            {
                Id = x.Id,
                Name = x.Name,
                Products = MapProducts(x.Products)
            })
            .ToList();

        foreach (var category in categories)
        {
            foreach (var product in category.Products)
            {
                var productInventory = inventory.FirstOrDefault(x => x.ProductId == product.Id);
                if (productInventory is null)
                    continue;

                var price = productInventory.UnitPrice;
                product.Price = price.ToMoney()!;

                var discount = discounts.FirstOrDefault(x => x.ProductId == product.Id);
                if (discount is null)
                    continue;

                var discountRate = Math.Clamp(discount.DiscountRate, 0, 100);
                product.DiscountRate = discountRate;
                product.HasDiscount = discountRate > 0;
                var discountAmount = Math.Round((price * discountRate) / 100d);
                product.PriceWithDiscount = (price - discountAmount).ToMoney();
            }
        }

        return categories;
    }

    private static List<ProductQueryModel> MapProducts(List<Product> products)
    {
        return products.Select(product => new ProductQueryModel
        {
            Id = product.Id,
            Category = product.Category.Name,
            Name = product.Name,
            Picture = product.Picture,
            PictureAlt = product.PictureAlt,
            PictureTitle = product.PictureTitle,
            Slug = product.Slug
        }).ToList();
    }
}