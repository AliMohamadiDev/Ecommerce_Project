using ShopManagement.Domain.ProductAgg;
using ShopManagement.Domain.ProductCategoryAgg;
using Xunit;

namespace Ecommerce.UnitTests.Domain;

public class ProductTests
{
    [Fact]
    public void Product_Edit_UpdatesFieldsAndPreservesPictureWhenBlank()
    {
        var product = new Product("Old", "P-1", "Short", "Description", "old.png",
            "alt", "title", 1, "old", "keys", "meta");

        product.Edit("New", "P-2", "New short", "New description", "",
            "new-alt", "new-title", 2, "new", "new-keys", "new-meta");

        Assert.Equal("New", product.Name);
        Assert.Equal("P-2", product.Code);
        Assert.Equal("old.png", product.Picture);
        Assert.Equal(2, product.CategoryId);
        Assert.Equal("new", product.Slug);
    }

    [Fact]
    public void ProductCategory_Edit_PreservesPictureWhenBlank()
    {
        var category = new ProductCategory("Old", "desc", "old.png", "alt",
            "title", "keys", "meta", "old");

        category.Edit("New", "new-desc", "", "new-alt", "new-title",
            "new-keys", "new-meta", "new");

        Assert.Equal("New", category.Name);
        Assert.Equal("new-desc", category.Description);
        Assert.Equal("old.png", category.Picture);
        Assert.Equal("new", category.Slug);
    }
}