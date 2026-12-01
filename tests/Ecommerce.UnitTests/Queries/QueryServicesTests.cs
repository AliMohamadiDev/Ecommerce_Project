using _01_LampshadeQuery.Contracts.Inventory;
using _01_LampshadeQuery.Query;
using BlogManagement.Domain.ArticleAgg;
using BlogManagement.Domain.ArticleCategoryAgg;
using BlogManagement.Infrastructure.EFCore;
using CommentManagement.Domain.CommentAgg;
using CommentManagement.Infrastructure.EFCore;
using DiscountManagement.Domain.CustomerDiscountAgg;
using DiscountManagement.Infrastructure.EFCore;
using InventoryManagement.Domain.InventoryAgg;
using InventoryManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Domain.ProductAgg;
using ShopManagement.Domain.ProductCategoryAgg;
using ShopManagement.Domain.ProductPictureAgg;
using ShopManagement.Domain.SlideAgg;
using ShopManagement.Infrastructure.EFCore;
using Xunit;

namespace Ecommerce.UnitTests.Queries;

public class QueryServicesTests
{
    [Fact]
    public void ArticleQuery_DetailsMapsCategoryAndOnlyPublishedComments()
    {
        var blogDatabase = NewDatabase();
        var commentDatabase = NewDatabase();

        long articleId;
        using (var blog = CreateBlogContext(blogDatabase))
        {
            var category = new ArticleCategory(
                "Engineering", "cover.png", "alt", "title", "Description",
                1, "engineering", "dotnet, backend", "meta", "https://example.test/engineering");
            blog.ArticleCategories.Add(category);
            blog.SaveChanges();

            var article = NewArticle(category.Id, "test-article", DateTime.Today);
            blog.Articles.Add(article);
            blog.SaveChanges();
            articleId = article.Id;
        }

        using (var comments = CreateCommentContext(commentDatabase))
        {
            var published = new Comment("Reader", "reader@example.test", "", "Visible comment", articleId, 2, 0);
            published.Confirm();
            comments.Comments.Add(published);

            var unconfirmed = new Comment("Pending", "pending@example.test", "", "Pending comment", articleId, 2, 0);
            comments.Comments.Add(unconfirmed);

            var canceled = new Comment("Canceled", "canceled@example.test", "", "Canceled comment", articleId, 2, 0);
            canceled.Cancel();
            comments.Comments.Add(canceled);
            comments.SaveChanges();
        }

        using var query = new ArticleQuery(
            CreateBlogContext(blogDatabase),
            CreateCommentContext(commentDatabase));

        var result = query.GetArticleDetails("test-article");

        Assert.NotNull(result);
        Assert.Equal("Engineering", result!.CategoryName);
        Assert.Equal("engineering", result.CategorySlug);
        Assert.Equal(articleId, result.Id);
        Assert.Equal(new[] { "dotnet", "backend" }, result.keywordList);
        var visibleComment = Assert.Single(result.Comments);
        Assert.Equal("Reader", visibleComment.Name);
        Assert.Equal("Visible comment", visibleComment.Message);
    }

    [Fact]
    public void ArticleQuery_LatestArticlesExcludesFutureAndReturnsNewestFirst()
    {
        var database = NewDatabase();
        using (var seed = CreateBlogContext(database))
        {
            var category = new ArticleCategory(
                "Engineering", "cover.png", "alt", "title", "Description",
                1, "engineering", "dotnet", "meta", "");
            seed.ArticleCategories.Add(category);
            seed.SaveChanges();

            for (var i = 0; i < 8; i++)
            {
                seed.Articles.Add(NewArticle(category.Id, $"article-{i}", DateTime.Today.AddDays(-i)));
            }

            seed.Articles.Add(NewArticle(category.Id, "future-article", DateTime.Today.AddDays(2)));
            seed.SaveChanges();
        }

        using var query = new ArticleQuery(
            CreateBlogContext(database),
            CreateCommentContext(NewDatabase()));

        var latest = query.LatestArticles();

        Assert.Equal(6, latest.Count);
        Assert.DoesNotContain(latest, article => article.Slug == "future-article");
        Assert.Equal("article-0", latest[0].Slug);
        Assert.Equal("article-5", latest[^1].Slug);
    }

    [Fact]
    public void ArticleCategoryQuery_MapsArticlesAndSplitsKeywordsSafely()
    {
        var database = NewDatabase();
        long categoryId;
        using (var seed = CreateBlogContext(database))
        {
            var category = new ArticleCategory(
                "Engineering", "cover.png", "alt", "title", "Description",
                4, "engineering", "dotnet, backend, architecture", "meta", "");
            seed.ArticleCategories.Add(category);
            seed.SaveChanges();
            categoryId = category.Id;

            seed.Articles.Add(NewArticle(category.Id, "article-a", DateTime.Today));
            seed.Articles.Add(NewArticle(category.Id, "article-b", DateTime.Today.AddDays(-1)));
            seed.SaveChanges();
        }

        using var context = CreateBlogContext(database);
        var query = new ArticleCategoryQuery(context);

        var detail = query.GetArticleCategory("engineering");
        var categories = query.GetArticleCategories();

        Assert.Equal(categoryId, context.ArticleCategories.Single().Id);
        Assert.Equal(2, detail.ArticlesCount);
        Assert.Equal(2, detail.Articles.Count);
        Assert.Equal(new[] { "dotnet", "backend", "architecture" }, detail.KeywordList);
        Assert.Equal("article-a", detail.Articles[0].Slug);
        Assert.Single(categories);
        Assert.Equal("Engineering", categories[0].Name);
        Assert.Equal(2, categories[0].ArticlesCount);
    }

    [Fact]
    public void ArticleCategoryQuery_WhenSlugIsMissingReturnsAnEmptyModel()
    {
        using var context = CreateBlogContext(NewDatabase());
        var query = new ArticleCategoryQuery(context);

        var result = query.GetArticleCategory("missing");

        Assert.NotNull(result);
        Assert.Empty(result.Articles);
        Assert.Empty(result.KeywordList);
        Assert.Equal(string.Empty, result.Keywords);
    }

    [Fact]
    public void SlideQuery_ReturnsOnlyActiveSlides()
    {
        var database = NewDatabase();
        using (var seed = CreateShopContext(database))
        {
            seed.Slides.Add(new Slide("active.png", "alt", "title", "heading", "title", "text", "/shop", "Shop"));
            var removed = new Slide("removed.png", "alt", "title", "heading", "title", "text", "/old", "Old");
            removed.Remove();
            seed.Slides.Add(removed);
            seed.SaveChanges();
        }

        using var context = CreateShopContext(database);
        var result = new SlideQuery(context).GetSlides();

        var slide = Assert.Single(result);
        Assert.Equal("active.png", slide.Picture);
        Assert.Equal("Shop", slide.BtnText);
        Assert.Equal("/shop", slide.Link);
    }

    [Fact]
    public void InventoryQuery_UsesPersistedOperationsWhenCheckingStock()
    {
        var inventoryDatabase = NewDatabase();
        var shopDatabase = NewDatabase();
        long productId;

        using (var shop = CreateShopContext(shopDatabase))
        {
            var category = NewProductCategory();
            shop.ProductCategories.Add(category);
            shop.SaveChanges();
            var product = NewProduct(category.Id, "Query stock test");
            shop.Products.Add(product);
            shop.SaveChanges();
            productId = product.Id;
        }

        using (var inventory = CreateInventoryContext(inventoryDatabase))
        {
            var stock = new Inventory(productId, 75);
            stock.Increase(8, 1, "Opening balance");
            stock.Reduce(3, 1, "Reserved", 9001);
            inventory.Inventory.Add(stock);
            inventory.SaveChanges();
        }

        // Use a fresh context so the test proves that the query eagerly loads
        // persisted operations instead of relying on an already tracked aggregate.
        using var query = new InventoryQuery(
            CreateInventoryContext(inventoryDatabase),
            CreateShopContext(shopDatabase));

        var enough = query.CheckStock(new IsInStock { ProductId = productId, Count = 5 });
        var tooMany = query.CheckStock(new IsInStock { ProductId = productId, Count = 6 });
        var invalid = query.CheckStock(new IsInStock { ProductId = productId, Count = -1 });

        Assert.True(enough.IsStock);
        Assert.False(tooMany.IsStock);
        Assert.Equal("Query stock test", tooMany.ProductName);
        Assert.False(invalid.IsStock);
    }

    [Fact]
    public void ProductQuery_DetailsMapsInventoryDiscountPicturesAndConfirmedComments()
    {
        var shopDb = NewDatabase();
        var inventoryDb = NewDatabase();
        var discountDb = NewDatabase();
        var commentDb = NewDatabase();
        long productId;

        using (var shop = CreateShopContext(shopDb))
        {
            var category = NewProductCategory();
            shop.ProductCategories.Add(category);
            shop.SaveChanges();

            var product = NewProduct(category.Id, "Query product");
            shop.Products.Add(product);
            shop.SaveChanges();
            productId = product.Id;

            shop.ProductPictures.Add(new ProductPicture(productId, "visible.png", "alt", "title"));
            var removedPicture = new ProductPicture(productId, "hidden.png", "alt", "title");
            removedPicture.Remove();
            shop.ProductPictures.Add(removedPicture);
            shop.SaveChanges();
        }

        using (var inventory = CreateInventoryContext(inventoryDb))
        {
            var stock = new Inventory(productId, 120);
            stock.Increase(7, 1, "Opening balance");
            stock.Reduce(2, 1, "Reserved", 9002);
            inventory.Inventory.Add(stock);
            inventory.SaveChanges();
        }

        using (var discounts = CreateDiscountContext(discountDb))
        {
            discounts.CustomerDiscounts.Add(new CustomerDiscount(
                productId, 25, DateTime.Today.AddDays(-1), DateTime.Today.AddDays(5), "Sale"));
            discounts.SaveChanges();
        }

        using (var comments = CreateCommentContext(commentDb))
        {
            var visible = new Comment("Reader", "reader@example.test", "", "Product feedback", productId, 1, 0);
            visible.Confirm();
            comments.Comments.Add(visible);

            var pending = new Comment("Pending", "pending@example.test", "", "Pending feedback", productId, 1, 0);
            comments.Comments.Add(pending);
            comments.SaveChanges();
        }

        using var query = new ProductQuery(
            CreateShopContext(shopDb),
            CreateInventoryContext(inventoryDb),
            CreateDiscountContext(discountDb),
            CreateCommentContext(commentDb));

        var productDetails = query.GetProductDetails("query-product");

        Assert.Equal(productId, productDetails.Id);
        Assert.Equal("Query product", productDetails.Name);
        Assert.Equal(120, productDetails.DoublePrice);
        Assert.True(productDetails.IsInStock);
        Assert.True(productDetails.HasDiscount);
        Assert.Equal(25, productDetails.DiscountRate);
        Assert.Single(productDetails.Pictures);
        Assert.Equal("visible.png", productDetails.Pictures[0].Picture);
        var comment = Assert.Single(productDetails.Comments);
        Assert.Equal("Product feedback", comment.Message);
    }

    [Fact]
    public void ProductQuery_SearchCapsResultsAndCheckInventoryStatusUsesCombinedQuantity()
    {
        var shopDb = NewDatabase();
        var inventoryDb = NewDatabase();
        long productId;

        using (var shop = CreateShopContext(shopDb))
        {
            var category = NewProductCategory();
            shop.ProductCategories.Add(category);
            shop.SaveChanges();

            for (var i = 0; i < 55; i++)
            {
                shop.Products.Add(NewProduct(category.Id, $"Searchable {i:00}"));
            }

            shop.SaveChanges();
            productId = shop.Products.OrderBy(x => x.Id).First().Id;
        }

        using (var inventory = CreateInventoryContext(inventoryDb))
        {
            var stock = new Inventory(productId, 10);
            stock.Increase(3, 1, "Opening balance");
            inventory.Inventory.Add(stock);
            inventory.SaveChanges();
        }

        using var query = new ProductQuery(
            CreateShopContext(shopDb),
            CreateInventoryContext(inventoryDb),
            CreateDiscountContext(NewDatabase()),
            CreateCommentContext(NewDatabase()));

        var results = query.Search("Searchable");
        var cart = new List<ShopManagement.Application.Contracts.Order.CartItem>
        {
            new() { Id = productId, Count = 3 },
            new() { Id = productId + 999, Count = 1 }
        };
        var checkedCart = query.CheckInventoryStatus(cart);

        Assert.Equal(50, results.Count);
        Assert.Equal(3, results.Count(x => x.IsInStock));
        Assert.True(checkedCart[0].IsInStock);
        Assert.False(checkedCart[1].IsInStock);
    }

    [Fact]
    public void ProductCategoryQuery_ReturnsProductsWithServerPriceAndDiscountAndHandlesUnknownSlug()
    {
        var shopDb = NewDatabase();
        var inventoryDb = NewDatabase();
        var discountDb = NewDatabase();
        long productId;

        using (var shop = CreateShopContext(shopDb))
        {
            var category = NewProductCategory();
            shop.ProductCategories.Add(category);
            shop.SaveChanges();
            var product = NewProduct(category.Id, "Category product");
            shop.Products.Add(product);
            shop.SaveChanges();
            productId = product.Id;
        }

        using (var inventory = CreateInventoryContext(inventoryDb))
        {
            var stock = new Inventory(productId, 100);
            stock.Increase(5, 1, "Opening balance");
            inventory.Inventory.Add(stock);
            inventory.SaveChanges();
        }

        using (var discounts = CreateDiscountContext(discountDb))
        {
            discounts.CustomerDiscounts.Add(new CustomerDiscount(
                productId, 20, DateTime.Today.AddDays(-1), DateTime.Today.AddDays(2), "Category sale"));
            discounts.SaveChanges();
        }

        using var query = new ProductCategoryQuery(
            CreateShopContext(shopDb),
            CreateInventoryContext(inventoryDb),
            CreateDiscountContext(discountDb));

        var categoryModel = query.GetProductCategoryWithProductsBy("test-category");
        var allCategories = query.GetProductCategories();
        var categoriesWithProducts = query.GetProductCategoriesWithProducts();
        var missing = query.GetProductCategoryWithProductsBy("missing");

        var productModel = Assert.Single(categoryModel.Products);
        Assert.Equal("Category product", productModel.Name);
        Assert.Equal(20, productModel.DiscountRate);
        Assert.True(productModel.HasDiscount);
        Assert.Single(allCategories);
        Assert.Single(categoriesWithProducts);
        Assert.Single(categoriesWithProducts[0].Products);
        Assert.Empty(missing.Products);
    }

    private static string NewDatabase() => "query-tests-" + Guid.NewGuid().ToString("N");

    private static BlogContext CreateBlogContext(string name) =>
        new(new DbContextOptionsBuilder<BlogContext>().UseInMemoryDatabase(name).Options);

    private static CommentContext CreateCommentContext(string name) =>
        new(new DbContextOptionsBuilder<CommentContext>().UseInMemoryDatabase(name).Options);

    private static DiscountContext CreateDiscountContext(string name) =>
        new(new DbContextOptionsBuilder<DiscountContext>().UseInMemoryDatabase(name).Options);

    private static InventoryContext CreateInventoryContext(string name) =>
        new(new DbContextOptionsBuilder<InventoryContext>().UseInMemoryDatabase(name).Options);

    private static ShopContext CreateShopContext(string name) =>
        new(new DbContextOptionsBuilder<ShopContext>().UseInMemoryDatabase(name).Options);

    private static Article NewArticle(long categoryId, string slug, DateTime publishDate) =>
        new("Title " + slug, "Short " + slug, "Full description", "article.png",
            "alt", "title", publishDate, slug, "dotnet, backend", "meta", "", categoryId);

    private static ProductCategory NewProductCategory() =>
        new("Test category", "Description", "category.png", "alt", "title",
            "test,category", "meta description", "test-category");

    private static Product NewProduct(long categoryId, string name) =>
        new(name, "SKU-" + Guid.NewGuid().ToString("N")[..8], "Short description",
            "Full description", "product.png", "alt", "title", categoryId,
            name.ToLowerInvariant().Replace(' ', '-'), "test,product", "meta description");
}