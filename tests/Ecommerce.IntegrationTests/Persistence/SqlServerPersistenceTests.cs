using Ecommerce.IntegrationTests.Infrastructure;
using AccountManagement.Domain.RoleAgg;
using AccountManagement.Infrastructure.EFCore;
using BlogManagement.Domain.ArticleCategoryAgg;
using BlogManagement.Infrastructure.EFCore;
using CommentManagement.Domain.CommentAgg;
using CommentManagement.Infrastructure.EFCore;
using DiscountManagement.Domain.CustomerDiscountAgg;
using DiscountManagement.Infrastructure.EFCore;
using InventoryManagement.Domain.InventoryAgg;
using InventoryManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Domain.OrderAgg;
using ShopManagement.Infrastructure.EFCore;
using Xunit;

namespace Ecommerce.IntegrationTests.Persistence;

public sealed class SqlServerPersistenceTests : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _fixture;

    public SqlServerPersistenceTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AccountContext_PersistsRoleAndOwnedPermissions()
    {
        await using var database = await _fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<AccountContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;

        await using (var context = new AccountContext(options))
        {
            await context.Database.EnsureCreatedAsync();
            context.Roles.Add(new Role("Content Editor", new List<Permission> { new(10), new(20) }));
            await context.SaveChangesAsync();
        }

        await using var verification = new AccountContext(options);
        var role = await verification.Roles.SingleAsync();
        Assert.Equal("Content Editor", role.Name);
        Assert.Equal(new[] { 10, 20 }, role.Permissions.Select(x => x.Code));
    }

    [Fact]
    public async Task BlogContext_PersistsArticleCategory()
    {
        await using var database = await _fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<BlogContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;

        await using (var context = new BlogContext(options))
        {
            await context.Database.EnsureCreatedAsync();
            context.ArticleCategories.Add(new ArticleCategory(
                "Engineering", "cover.png", "alt", "title", "Category description",
                1, "engineering", "dotnet", "Meta description", "https://example.com/engineering"));
            await context.SaveChangesAsync();
        }

        await using var verification = new BlogContext(options);
        var category = await verification.ArticleCategories.SingleAsync();
        Assert.Equal("Engineering", category.Name);
        Assert.Equal("engineering", category.Slug);
        Assert.Equal(1, category.ShowOrder);
    }

    [Fact]
    public async Task CommentContext_PersistsRootAndReplyCommentsWithoutSelfCascadeForeignKey()
    {
        await using var database = await _fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<CommentContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;

        long rootCommentId;
        await using (var context = new CommentContext(options))
        {
            await context.Database.EnsureCreatedAsync();

            var root = new Comment("Reader", "reader@example.com", "", "Root message", 12, 1, 0);
            root.Confirm();
            context.Comments.Add(root);
            await context.SaveChangesAsync();
            rootCommentId = root.Id;

            var reply = new Comment("Author", "author@example.com", "", "Reply message", 12, 1, rootCommentId);
            reply.Confirm();
            context.Comments.Add(reply);
            await context.SaveChangesAsync();
        }

        await using var verification = new CommentContext(options);
        var persistedComments = await verification.Comments.OrderBy(x => x.Id).ToListAsync();

        Assert.Equal(2, persistedComments.Count);
        Assert.Equal(0, persistedComments[0].ParentId);
        Assert.Equal(rootCommentId, persistedComments[1].ParentId);
        Assert.All(persistedComments, comment =>
        {
            Assert.True(comment.IsConfirmed);
            Assert.False(comment.IsCanceled);
        });
    }
    [Fact]
    public async Task DiscountContext_PersistsCustomerDiscountWindowAndReason()
    {
        await using var database = await _fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<DiscountContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;

        var start = new DateTime(2026, 1, 1);
        var end = new DateTime(2026, 2, 1);

        await using (var context = new DiscountContext(options))
        {
            await context.Database.EnsureCreatedAsync();
            context.CustomerDiscounts.Add(new CustomerDiscount(23, 15, start, end, "New year"));
            await context.SaveChangesAsync();
        }

        await using var verification = new DiscountContext(options);
        var discount = await verification.CustomerDiscounts.SingleAsync();
        Assert.Equal(23, discount.ProductId);
        Assert.Equal(15, discount.DiscountRate);
        Assert.Equal(start, discount.StartDate);
        Assert.Equal(end, discount.EndDate);
        Assert.Equal("New year", discount.Reason);
    }

    [Fact]
    public async Task InventoryContext_PersistsOperationsAndRehydratesDomainAggregate()
    {
        await using var database = await _fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<InventoryContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;

        await using (var context = new InventoryContext(options))
        {
            await context.Database.EnsureCreatedAsync();

            var inventory = new Inventory(101, 125.75);
            inventory.Increase(8, 7, "initial stock");
            inventory.Reduce(3, 9, "test order", 4001);

            context.Inventory.Add(inventory);
            await context.SaveChangesAsync();
        }

        await using (var verification = new InventoryContext(options))
        {
            var persisted = await verification.Inventory
                .Include(x => x.Operations)
                .SingleAsync(x => x.ProductId == 101);

            Assert.Equal(5, persisted.CalculateCurrentCount());
            Assert.Equal(2, persisted.Operations.Count);
            Assert.Contains(persisted.Operations, operation => operation.OrderId == 4001 && !operation.Operation);
        }
    }

    [Fact]
    public async Task ShopContext_PersistsOrderPaymentAuthorityAndItems()
    {
        await using var database = await _fixture.CreateDatabaseAsync();
        var options = new DbContextOptionsBuilder<ShopContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;

        await using (var context = new ShopContext(options))
        {
            await context.Database.EnsureCreatedAsync();

            var order = new Order(42, 1, 200, 20, 180);
            order.SetPaymentAuthority("authority-for-order");
            order.AddItem(new OrderItem(101, 2, 100, 10));

            context.Orders.Add(order);
            await context.SaveChangesAsync();
        }

        await using (var verification = new ShopContext(options))
        {
            var persisted = await verification.Orders
                .Include(x => x.Items)
                .SingleAsync(x => x.AccountId == 42);

            Assert.Equal("authority-for-order", persisted.PaymentAuthority);
            Assert.Equal(1, persisted.PaymentMethod);
            Assert.Single(persisted.Items);
            Assert.Equal(101, persisted.Items[0].ProductId);
            Assert.Equal(2, persisted.Items[0].Count);
        }
    }
}