using AccountManagement.Domain.AccountAgg;
using AccountManagement.Domain.RoleAgg;
using AccountManagement.Infrastructure.EFCore;
using AccountManagement.Infrastructure.EFCore.Repository;
using AccountManagement.Application.Contracts.Account;
using AccountManagement.Application.Contracts.Role;
using BlogManagement.Domain.ArticleAgg;
using BlogManagement.Domain.ArticleCategoryAgg;
using BlogManagement.Infrastructure.EFCore;
using BlogManagement.Infrastructure.EFCore.Repository;
using BlogManagement.Application.Contracts.Article;
using BlogManagement.Application.Contracts.ArticleCategory;
using CommentManagement.Domain.CommentAgg;
using CommentManagement.Infrastructure.EFCore;
using CommentManagement.Infrastructure.EFCore.Repository;
using CommentManagement.Application.Contracts.Comment;
using DiscountManagement.Domain.ColleagueDiscountAgg;
using DiscountManagement.Domain.CustomerDiscountAgg;
using DiscountManagement.Infrastructure.EFCore;
using DiscountManagement.Infrastructure.EFCore.Repository;
using DiscountManagement.Application.Contracts.ColleagueDiscount;
using DiscountManagement.Application.Contracts.CustomerDiscount;
using InventoryManagement.Domain.InventoryAgg;
using InventoryManagement.Infrastructure.EFCore;
using InventoryManagement.Infrastructure.EFCore.Repository;
using InventoryManagement.Application.Contracts.Inventory;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Domain.OrderAgg;
using ShopManagement.Domain.ProductAgg;
using ShopManagement.Domain.ProductCategoryAgg;
using ShopManagement.Domain.ProductPictureAgg;
using ShopManagement.Domain.SlideAgg;
using ShopManagement.Infrastructure.EFCore;
using ShopManagement.Infrastructure.EFCore.Repository;
using ShopManagement.Application.Contracts.Order;
using ShopManagement.Application.Contracts.Product;
using ShopManagement.Application.Contracts.ProductCategory;
using ShopManagement.Application.Contracts.ProductPicture;
using ShopManagement.Application.Contracts.Slide;
using Xunit;

namespace Ecommerce.UnitTests.Infrastructure;

public class RepositoryTests
{
    [Fact]
    public void AccountRepository_SearchAndGetMethodsMapAccountAndRole()
    {
        using var context = CreateAccountContext(NewDatabase());
        var role = new Role("Content Editor", new List<Permission> { new(10), new(20) });
        context.Roles.Add(role);
        context.SaveChanges();

        var account = new Account("Ali Developer", "ali.dev", "hash", "09120000000",
            role.Id, "profile.png");
        context.Accounts.Add(account);
        context.SaveChanges();

        var repository = new AccountRepository(context);
        var results = repository.Search(new AccountSearchModel
        {
            Fullname = "Ali",
            Username = "ali.",
            Mobile = "0912",
            RoleId = role.Id
        });
        var result = Assert.Single(results);
        var details = repository.GetDetails(account.Id);

        Assert.Equal("Ali Developer", result.Fullname);
        Assert.Equal("Content Editor", result.Role);
        Assert.Equal(account.Id, details.Id);
        Assert.Equal("ali.dev", repository.GetBy("ali.dev").Username);
        Assert.Single(repository.GetAccounts());
    }

    [Fact]
    public void RoleRepository_MapsPermissionCodesAndListsRoles()
    {
        using var context = CreateAccountContext(NewDatabase());
        var role = new Role("Administrator", new List<Permission> { new(1), new(2), new(7) });
        context.Roles.Add(role);
        context.SaveChanges();

        var repository = new RoleRepository(context);
        var edit = repository.GetDetails(role.Id);

        Assert.Equal("Administrator", edit.Name);
        Assert.Equal(new[] { 1, 2, 7 }, edit.Permissions);
        Assert.Equal("Administrator", Assert.Single(repository.List()).Name);
        Assert.True(repository.Exists(x => x.Name == "Administrator"));
    }

    [Fact]
    public void ArticleCategoryRepository_SearchAndDetailsIncludeArticleCount()
    {
        using var context = CreateBlogContext(NewDatabase());
        var category = NewArticleCategory("Engineering", "engineering");
        context.ArticleCategories.Add(category);
        context.SaveChanges();
        context.Articles.Add(NewArticle(category.Id, "repository-article"));
        context.Articles.Add(NewArticle(category.Id, "repository-article-2"));
        context.SaveChanges();

        var repository = new ArticleCategoryRepository(context);
        var result = Assert.Single(repository.Search(new ArticleCategorySearchModel { Name = "Eng" }));
        var details = repository.GetDetails(category.Id);

        Assert.Equal("engineering", repository.GetSlugBy(category.Id));
        Assert.Equal(2, result.ArticlesCount);
        Assert.Equal("Engineering", details.Name);
        Assert.Single(repository.GetArticleCategories());
    }

    [Fact]
    public void ArticleRepository_SearchMapsCategoryAndHandlesMissingDetails()
    {
        using var context = CreateBlogContext(NewDatabase());
        var category = NewArticleCategory("Engineering", "engineering");
        context.ArticleCategories.Add(category);
        context.SaveChanges();

        var article = NewArticle(category.Id, "repository-test-article");
        context.Articles.Add(article);
        context.SaveChanges();

        var repository = new ArticleRepository(context);
        var results = repository.Search(new ArticleSearchModel { Title = "repository", CategoryId = category.Id });
        var result = Assert.Single(results);
        var details = repository.GetDetails(article.Id);
        var withCategory = repository.GetWithCategory(article.Id);
        var missing = repository.GetDetails(long.MaxValue);

        Assert.Equal("Engineering", result.Category);
        Assert.Equal(category.Id, result.CategoreyId);
        Assert.Equal("repository-test-article", details.Slug);
        Assert.Equal("Engineering", withCategory.Category.Name);
        Assert.Equal(0, missing.Id);
    }

    [Fact]
    public void CommentRepository_SearchFiltersByNameAndEmail()
    {
        using var context = CreateCommentContext(NewDatabase());
        context.Comments.Add(new Comment("Reader One", "one@example.test", "", "Message 1", 1, 1, 0));
        context.Comments.Add(new Comment("Reader Two", "two@example.test", "", "Message 2", 1, 1, 0));
        context.Comments.Add(new Comment("Writer", "writer@example.test", "", "Message 3", 2, 2, 0));
        context.SaveChanges();

        var repository = new CommentRepository(context);
        var results = repository.Search(new CommentSearchModel
        {
            Name = "Reader",
            Email = "example.test"
        });

        Assert.Equal(2, results.Count);
        Assert.All(results, result => Assert.Contains("Reader", result.Name));
    }

    [Fact]
    public void DiscountRepositories_ResolveProductNamesAndApplyProductFilters()
    {
        var productId = SeedProduct(out var shopContext, out var shopDb);
        using (shopContext)
        using (var discountContext = CreateDiscountContext(NewDatabase()))
        {
            discountContext.ColleagueDiscounts.Add(new ColleagueDiscount(productId, 15));
            discountContext.ColleagueDiscounts.Add(new ColleagueDiscount(productId + 999, 5));
            discountContext.CustomerDiscounts.Add(new CustomerDiscount(
                productId, 20, DateTime.Today.AddDays(-1), DateTime.Today.AddDays(10), "Seasonal offer"));
            discountContext.SaveChanges();

            var colleagueRepository = new ColleagueDiscountRepository(discountContext, shopContext);
            var customerRepository = new CustomerDiscountRepository(discountContext, shopContext);

            var colleague = Assert.Single(colleagueRepository.Search(new ColleagueDiscountSearchModel
            {
                ProductId = productId
            }));
            var customer = Assert.Single(customerRepository.Search(new CustomerDiscountSearchModel
            {
                ProductId = productId
            }));
            var customerDetails = customerRepository.GetDetails(customer.Id);

            Assert.Equal("Repository product", colleague.Product);
            Assert.Equal(15, colleague.DiscountRate);
            Assert.Equal("Repository product", customer.Product);
            Assert.Equal("Seasonal offer", customerDetails.Reason);
        }
    }

    [Fact]
    public void InventoryRepository_SearchAndOperationLogLoadTheAggregateAndOperator()
    {
        var productId = SeedProduct(out var shopContext, out var shopDb);
        using (shopContext)
        using (var accountContext = CreateAccountContext(NewDatabase()))
        using (var inventoryContext = CreateInventoryContext(NewDatabase()))
        {
            var role = new Role("Operator", new List<Permission>());
            accountContext.Roles.Add(role);
            accountContext.SaveChanges();
            var account = new Account("Warehouse Operator", "operator", "hash", "09121111111",
                role.Id, "operator.png");
            accountContext.Accounts.Add(account);
            accountContext.SaveChanges();

            var inventory = new Inventory(productId, 88);
            inventory.Increase(12, account.Id, "Initial stock");
            inventory.Reduce(4, account.Id, "Customer order", 7001);
            inventoryContext.Inventory.Add(inventory);
            inventoryContext.SaveChanges();

            var repository = new InventoryRepository(inventoryContext, shopContext, accountContext);
            var details = repository.GetDetails(inventory.Id);
            var result = Assert.Single(repository.Search(new InventorySearchModel
            {
                ProductId = productId
            }));
            var operations = repository.GetOperationLog(inventory.Id);
            var loaded = repository.GetBy(productId);

            Assert.Equal(88, details.UnitPrice);
            Assert.Equal(8, result.CurrentCount);
            Assert.Equal("Repository product", result.Product);
            Assert.Equal(8, loaded.CalculateCurrentCount());
            Assert.Equal(2, operations.Count);
            Assert.All(operations, operation => Assert.Equal("Warehouse Operator", operation.Operator));
        }
    }

    [Fact]
    public void OrderRepository_MapsAccountProductItemsAndPaymentMetadata()
    {
        var role = new Role("Customer", new List<Permission>());
        using var accountContext = CreateAccountContext(NewDatabase());
        accountContext.Roles.Add(role);
        accountContext.SaveChanges();
        var account = new Account("Order Customer", "order.customer", "hash", "09120000000",
            role.Id, "avatar.png");
        accountContext.Accounts.Add(account);
        accountContext.SaveChanges();

        using var shopContext = CreateShopContext(NewDatabase());
        var category = NewProductCategory();
        shopContext.ProductCategories.Add(category);
        shopContext.SaveChanges();
        var product = NewProduct(category.Id, "Order item product");
        shopContext.Products.Add(product);
        shopContext.SaveChanges();

        var order = new Order(account.Id, 2, 300, 30, 270);
        order.AddItem(new OrderItem(product.Id, 3, 100, 10));
        shopContext.Orders.Add(order);
        shopContext.SaveChanges();

        var repository = new OrderRepository(shopContext, accountContext);
        var listed = Assert.Single(repository.Search(new OrderSearchModel
        {
            AccountId = account.Id,
            IsCanceled = false
        }));
        var item = Assert.Single(repository.GetItems(order.Id));
        var loaded = repository.GetWithItems(order.Id);

        Assert.Equal("Order Customer", listed.AccountFullname);
        Assert.Equal(270, repository.GetAmountBy(order.Id));
        Assert.Equal("Order item product", item.Product);
        Assert.Equal(3, item.Count);
        Assert.Single(loaded.Items);
    }

    [Fact]
    public void ProductRepository_SearchAndGetMethodsMapCategory()
    {
        using var context = CreateShopContext(NewDatabase());
        var category = NewProductCategory();
        context.ProductCategories.Add(category);
        context.SaveChanges();
        var product = NewProduct(category.Id, "Mapped product");
        context.Products.Add(product);
        context.SaveChanges();

        var repository = new ProductRepository(context);
        var results = repository.Search(new ProductSearchModel
        {
            Name = "Mapped",
            Code = "SKU-",
            CategoryId = category.Id
        });
        var result = Assert.Single(results);
        var details = repository.GetDetails(product.Id);
        var withCategory = repository.GetProductWithCategory(product.Id);

        Assert.Equal("Mapped product", result.Name);
        Assert.Equal("Test category", result.Category);
        Assert.Equal(product.Slug, details.Slug);
        Assert.Equal("Test category", withCategory.Category.Name);
        Assert.Single(repository.GetProducts());
    }

    [Fact]
    public void ProductCategoryRepository_SearchAndGetMethodsReturnCategories()
    {
        using var context = CreateShopContext(NewDatabase());
        var category = NewProductCategory();
        context.ProductCategories.Add(category);
        context.SaveChanges();
        context.Products.Add(NewProduct(category.Id, "Category product"));
        context.SaveChanges();

        var repository = new ProductCategoryRepository(context);
        var result = Assert.Single(repository.Search(new ProductCategorySearchModel { Name = "Test" }));
        var details = repository.GetDetails(category.Id);

        Assert.Equal("test-category", repository.GetCategorySlugById(category.Id));
        Assert.Equal("Test category", details.Name);
        Assert.Equal("Test category", result.Name);
        Assert.Equal(1, Assert.Single(repository.GetProductCategories()).ProductsCount);
        Assert.Single(repository.GetAll());
    }

    [Fact]
    public void ProductPictureRepository_SearchAndGetMethodsIncludeProduct()
    {
        using var context = CreateShopContext(NewDatabase());
        var category = NewProductCategory();
        context.ProductCategories.Add(category);
        context.SaveChanges();
        var product = NewProduct(category.Id, "Picture owner");
        context.Products.Add(product);
        context.SaveChanges();

        var picture = new ProductPicture(product.Id, "detail.png", "alt", "title");
        context.ProductPictures.Add(picture);
        context.SaveChanges();

        var repository = new ProductPictureRepository(context);
        var result = Assert.Single(repository.Search(new ProductPictureSearchModel
        {
            ProductId = product.Id
        }));
        var details = repository.GetDetails(picture.Id);
        var withProduct = repository.GetWithProductAndCategory(picture.Id);

        Assert.Equal("alt", details.PictureAlt);
        Assert.Equal("Picture owner", result.Product);
        Assert.Equal("Test category", withProduct.Product.Category.Name);
    }

    [Fact]
    public void SlideRepository_ReturnsDetailsAndListsRemovedState()
    {
        using var context = CreateShopContext(NewDatabase());
        var slide = new Slide("hero.png", "alt", "title", "heading", "main title",
            "message", "/shop", "Shop");
        slide.Remove();
        context.Slides.Add(slide);
        context.SaveChanges();

        var repository = new SlideRepository(context);
        var result = Assert.Single(repository.GetList());
        var details = repository.GetDetails(slide.Id);

        Assert.True(result.IsRemoved);
        Assert.Equal("hero.png", result.Picture);
        Assert.Equal("heading", details.Heading);
        Assert.Equal("/shop", details.Link);
    }

    private static long SeedProduct(out ShopContext context, out string database)
    {
        database = NewDatabase();
        context = CreateShopContext(database);
        var category = NewProductCategory();
        context.ProductCategories.Add(category);
        context.SaveChanges();
        var product = NewProduct(category.Id, "Repository product");
        context.Products.Add(product);
        context.SaveChanges();
        return product.Id;
    }

    private static string NewDatabase() => "repository-tests-" + Guid.NewGuid().ToString("N");

    private static AccountContext CreateAccountContext(string name) =>
        new(new DbContextOptionsBuilder<AccountContext>().UseInMemoryDatabase(name).Options);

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

    private static ArticleCategory NewArticleCategory(string name, string slug) =>
        new(name, "cover.png", "alt", "title", "Description", 1, slug, "dotnet, backend", "meta", "");

    private static Article NewArticle(long categoryId, string slug) =>
        new("Title " + slug, "Short description", "Article body", "cover.png", "alt", "title",
            DateTime.Today, slug, "dotnet, backend", "meta", "", categoryId);

    private static ProductCategory NewProductCategory() =>
        new("Test category", "Description", "category.png", "alt", "title",
            "test,category", "meta description", "test-category");

    private static Product NewProduct(long categoryId, string name) =>
        new(name, "SKU-" + Guid.NewGuid().ToString("N")[..8], "Short description",
            "Full description", "product.png", "alt", "title", categoryId,
            name.ToLowerInvariant().Replace(' ', '-'), "test,product", "meta description");
}