using _0_Framework.Application;
using _01_LampshadeQuery.Contracts.Comment;
using _01_LampshadeQuery.Contracts.Product;
using CommentManagement.Infrastructure.EFCore;
using DiscountManagement.Infrastructure.EFCore;
using InventoryManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Application.Contracts.Order;
using ShopManagement.Domain.ProductPictureAgg;
using ShopManagement.Infrastructure.EFCore;

namespace _01_LampshadeQuery.Query;

public class ProductQuery : IProductQuery
{
    private const int MaximumSearchResults = 50;
    private const int MaximumDisplayedComments = 100;

    private readonly ShopContext _shopContext;
    private readonly CommentContext _commentContext;
    private readonly DiscountContext _discountContext;
    private readonly InventoryContext _inventoryContext;

    public ProductQuery(
        ShopContext shopContext,
        InventoryContext inventoryContext,
        DiscountContext discountContext,
        CommentContext commentContext)
    {
        _shopContext = shopContext;
        _commentContext = commentContext;
        _discountContext = discountContext;
        _inventoryContext = inventoryContext;
    }

    public ProductQueryModel GetProductDetails(string slug)
    {
        var entity = _shopContext.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.ProductPictures)
            .FirstOrDefault(x => x.Slug == slug);

        if (entity is null)
            return new ProductQueryModel();

        var product = new ProductQueryModel
        {
            Id = entity.Id,
            Category = entity.Category.Name,
            CategoryId = entity.CategoryId,
            CategorySlug = entity.Category.Slug,
            Name = entity.Name,
            Picture = entity.Picture,
            PictureAlt = entity.PictureAlt,
            PictureTitle = entity.PictureTitle,
            Slug = entity.Slug,
            Code = entity.Code,
            Description = entity.Description,
            ShortDescription = entity.ShortDescription,
            Keywords = entity.Keywords,
            MetaDescription = entity.MetaDescription,
            Pictures = MapProductPictures(entity.ProductPictures)
        };

        var inventory = _inventoryContext.Inventory
            .AsNoTracking()
            .Include(x => x.Operations)
            .FirstOrDefault(x => x.ProductId == product.Id);

        if (inventory is not null)
        {
            product.IsInStock = inventory.CalculateCurrentCount() > 0;
            product.DoublePrice = inventory.UnitPrice;
            product.Price = inventory.UnitPrice.ToMoney()!;

            var discount = _discountContext.CustomerDiscounts
                .AsNoTracking()
                .Where(x => x.ProductId == product.Id &&
                            x.StartDate <= DateTime.Now &&
                            x.EndDate > DateTime.Now)
                .OrderByDescending(x => x.DiscountRate)
                .ThenByDescending(x => x.EndDate)
                .Select(x => new { x.DiscountRate, x.EndDate })
                .FirstOrDefault();

            ApplyDiscount(product, inventory.UnitPrice, discount?.DiscountRate, discount?.EndDate);
        }

        product.Comments = _commentContext.Comments
            .AsNoTracking()
            .Where(x => !x.IsCanceled &&
                        x.IsConfirmed &&
                        x.Type == CommentType.Product &&
                        x.OwnerRecordId == product.Id)
            .OrderByDescending(x => x.Id)
            .Take(MaximumDisplayedComments)
            .Select(x => new CommentQueryModel
            {
                Id = x.Id,
                Message = x.Message,
                Name = x.Name,
                CreationDate = x.CreationDate.ToFarsi()
            })
            .ToList();

        return product;
    }

    private static List<ProductPictureQueryModel> MapProductPictures(IEnumerable<ProductPicture> pictures)
    {
        return pictures
            .Where(x => !x.IsRemoved)
            .Select(x => new ProductPictureQueryModel
            {
                IsRemoved = x.IsRemoved,
                Picture = x.Picture,
                PictureAlt = x.PictureAlt,
                PictureTitle = x.PictureTitle,
                ProductId = x.ProductId
            })
            .ToList();
    }

    public List<ProductQueryModel> GetLatestArrivals()
    {
        var products = _shopContext.Products
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(6)
            .Select(product => new ProductQueryModel
            {
                Id = product.Id,
                Category = product.Category.Name,
                Name = product.Name,
                Picture = product.Picture,
                PictureAlt = product.PictureAlt,
                PictureTitle = product.PictureTitle,
                Slug = product.Slug
            })
            .ToList();

        ApplyCurrentPricesAndDiscounts(products, includeDiscountExpiry: false);
        return products;
    }

    public List<ProductQueryModel> Search(string value)
    {
        var query = _shopContext.Products
            .AsNoTracking()
            .Select(product => new ProductQueryModel
            {
                Id = product.Id,
                Category = product.Category.Name,
                Name = product.Name,
                Picture = product.Picture,
                PictureAlt = product.PictureAlt,
                PictureTitle = product.PictureTitle,
                Slug = product.Slug,
                CategorySlug = product.Category.Slug,
                ShortDescription = product.ShortDescription
            });

        if (!string.IsNullOrWhiteSpace(value))
        {
            var searchTerm = value.Trim();
            query = query.Where(x =>
                x.Name.Contains(searchTerm) ||
                x.ShortDescription.Contains(searchTerm));
        }

        var products = query
            .OrderByDescending(x => x.Id)
            .Take(MaximumSearchResults)
            .ToList();

        ApplyCurrentPricesAndDiscounts(products, includeDiscountExpiry: true);
        return products;
    }

    private void ApplyCurrentPricesAndDiscounts(
        List<ProductQueryModel> products,
        bool includeDiscountExpiry)
    {
        if (products.Count == 0)
            return;

        var productIds = products.Select(x => x.Id).ToList();
        var now = DateTime.Now;

        var inventories = _inventoryContext.Inventory
            .AsNoTracking()
            .Include(x => x.Operations)
            .Where(x => productIds.Contains(x.ProductId))
            .ToList()
            .ToDictionary(x => x.ProductId);

        var discounts = _discountContext.CustomerDiscounts
            .AsNoTracking()
            .Where(x => productIds.Contains(x.ProductId) &&
                        x.StartDate <= now &&
                        x.EndDate > now)
            .Select(x => new { x.ProductId, x.DiscountRate, x.EndDate })
            .ToList()
            .GroupBy(x => x.ProductId)
            .ToDictionary(
                group => group.Key,
                group => group.OrderByDescending(x => x.DiscountRate)
                    .ThenByDescending(x => x.EndDate)
                    .First());

        foreach (var product in products)
        {
            if (!inventories.TryGetValue(product.Id, out var inventory))
                continue;

            product.IsInStock = inventory.CalculateCurrentCount() > 0;
            product.Price = inventory.UnitPrice.ToMoney()!;

            if (discounts.TryGetValue(product.Id, out var discount))
            {
                ApplyDiscount(
                    product,
                    inventory.UnitPrice,
                    discount.DiscountRate,
                    includeDiscountExpiry ? discount.EndDate : null);
            }
        }
    }

    private static void ApplyDiscount(
        ProductQueryModel product,
        double unitPrice,
        int? discountRate,
        DateTime? endDate)
    {
        if (!discountRate.HasValue)
            return;

        var rate = Math.Clamp(discountRate.Value, 0, 100);
        product.DiscountRate = rate;
        product.HasDiscount = rate > 0;

        if (endDate.HasValue)
            product.DiscountExpireDate = endDate.Value.ToDiscountFormat();

        var discountAmount = Math.Round((unitPrice * rate) / 100d);
        product.PriceWithDiscount = (unitPrice - discountAmount).ToMoney();
    }

    public List<CartItem> CheckInventoryStatus(List<CartItem> cartItems)
    {
        if (cartItems is null || cartItems.Count == 0)
            return new List<CartItem>();

        var productIds = cartItems.Select(x => x.Id).Distinct().ToList();
        var inventories = _inventoryContext.Inventory
            .AsNoTracking()
            .Include(x => x.Operations)
            .Where(x => productIds.Contains(x.ProductId))
            .ToList()
            .ToDictionary(x => x.ProductId);

        foreach (var item in cartItems)
        {
            item.IsInStock =
                inventories.TryGetValue(item.Id, out var inventory) &&
                item.Count > 0 &&
                inventory.CalculateCurrentCount() >= item.Count;
        }

        return cartItems;
    }
}
