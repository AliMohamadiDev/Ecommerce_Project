using _0_Framework.Application;
using Microsoft.AspNetCore.Http;
using Moq;
using ShopManagement.Application;
using ShopManagement.Application.Contracts.Order;
using ShopManagement.Application.Contracts.Product;
using ShopManagement.Application.Contracts.ProductCategory;
using ShopManagement.Application.Contracts.ProductPicture;
using ShopManagement.Application.Contracts.Slide;
using ShopManagement.Domain.ProductAgg;
using ShopManagement.Domain.ProductCategoryAgg;
using ShopManagement.Domain.ProductPictureAgg;
using ShopManagement.Domain.SlideAgg;
using Xunit;

namespace Ecommerce.UnitTests.Application;

public class ShopApplicationTests
{
    [Fact]
    public void ProductCreate_RejectsIncompleteCommandWithoutRepositoryCalls()
    {
        var products = new Mock<IProductRepository>();
        var app = new ProductApplication(products.Object, Mock.Of<IFileUploader>(), Mock.Of<IProductCategoryRepository>());

        var result = app.Create(new CreateProduct { Name = "Incomplete" });

        Assert.False(result.IsSucceeded);
        products.Verify(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()), Times.Never);
        products.Verify(x => x.Create(It.IsAny<Product>()), Times.Never);
    }

    [Fact]
    public void ProductCreate_WhenDuplicateExists_DoesNotUploadOrSave()
    {
        var products = new Mock<IProductRepository>();
        products.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()))
            .Returns(true);
        var uploader = new Mock<IFileUploader>();
        var app = new ProductApplication(products.Object, uploader.Object, Mock.Of<IProductCategoryRepository>());

        var result = app.Create(ValidProductCommand());

        Assert.False(result.IsSucceeded);
        uploader.Verify(x => x.Upload(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
        products.Verify(x => x.Create(It.IsAny<Product>()), Times.Never);
        products.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void ProductCreate_PersistsMappedDescriptionAndGeneratedSlug()
    {
        var products = new Mock<IProductRepository>();
        products.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<Product, bool>>>()))
            .Returns(false);
        var categories = new Mock<IProductCategoryRepository>();
        categories.Setup(x => x.GetCategorySlugById(7)).Returns("hardware");
        var uploader = new Mock<IFileUploader>();
        uploader.Setup(x => x.Upload(It.IsAny<IFormFile>(), "hardware/test-product")).Returns("picture.png");
        Product? created = null;
        products.Setup(x => x.Create(It.IsAny<Product>())).Callback<Product>(product => created = product);
        var app = new ProductApplication(products.Object, uploader.Object, categories.Object);

        var result = app.Create(ValidProductCommand());

        Assert.True(result.IsSucceeded);
        Assert.NotNull(created);
        Assert.Equal("test-product", created!.Slug);
        Assert.Equal("Full product description", created.Description);
        Assert.Equal("SEO description", created.MetaDescription);
        Assert.Equal("picture.png", created.Picture);
        products.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public void ProductEdit_WhenProductIsMissing_ReturnsFailureWithoutSaving()
    {
        var products = new Mock<IProductRepository>();
        products.Setup(x => x.GetProductWithCategory(7)).Returns((Product)null!);
        var uploader = new Mock<IFileUploader>();
        var app = new ProductApplication(products.Object, uploader.Object, Mock.Of<IProductCategoryRepository>());

        var result = app.Edit(new EditProduct
        {
            Id = 7,
            Name = "Name",
            Code = "Code",
            Slug = "slug",
            ShortDescription = "Short",
            CategoryId = 1
        });

        Assert.False(result.IsSucceeded);
        uploader.Verify(x => x.Upload(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
        products.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void ProductCategoryCreate_WhenNameExists_DoesNotUploadOrPersist()
    {
        var categories = new Mock<IProductCategoryRepository>();
        categories.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<ProductCategory, bool>>>()))
            .Returns(true);
        var uploader = new Mock<IFileUploader>();
        var app = new ProductCategoryApplication(categories.Object, uploader.Object);

        var result = app.Create(new CreateProductCategory { Name = "Duplicate", Slug = "duplicate" });

        Assert.False(result.IsSucceeded);
        uploader.Verify(x => x.Upload(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
        categories.Verify(x => x.Create(It.IsAny<ProductCategory>()), Times.Never);
    }

    [Fact]
    public void ProductCategoryEdit_WhenMissing_ReturnsFailure()
    {
        var categories = new Mock<IProductCategoryRepository>();
        categories.Setup(x => x.Get(1)).Returns((ProductCategory)null!);
        var app = new ProductCategoryApplication(categories.Object, Mock.Of<IFileUploader>());

        var result = app.Edit(new EditProductCategory { Id = 1 });

        Assert.False(result.IsSucceeded);
        categories.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void ProductPictureRemove_MarksPictureRemovedAndSaves()
    {
        var picture = new ProductPicture(7, "picture.png", "alt", "title");
        var repository = new Mock<IProductPictureRepository>();
        repository.Setup(x => x.Get(9)).Returns(picture);
        var app = new ProductPictureApplication(repository.Object, Mock.Of<IFileUploader>(),
            Mock.Of<IProductRepository>());

        var result = app.Remove(9);

        Assert.True(result.IsSucceeded);
        Assert.True(picture.IsRemoved);
        repository.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public void ProductPictureEdit_WhenMissingReturnsFailureWithoutUploading()
    {
        var repository = new Mock<IProductPictureRepository>();
        repository.Setup(x => x.GetWithProductAndCategory(9)).Returns((ProductPicture)null!);
        var uploader = new Mock<IFileUploader>();
        var app = new ProductPictureApplication(repository.Object, uploader.Object, Mock.Of<IProductRepository>());

        var result = app.Edit(new EditProductPicture { Id = 9 });

        Assert.False(result.IsSucceeded);
        uploader.Verify(x => x.Upload(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void SlideRestore_MakesRemovedSlideVisibleAndSaves()
    {
        var slide = new Slide("slide.png", "alt", "picture title", "heading", "title", "text", "/shop", "shop");
        slide.Remove();
        var repository = new Mock<ISlideRepository>();
        repository.Setup(x => x.Get(5)).Returns(slide);
        var app = new SlideApplication(repository.Object, Mock.Of<IFileUploader>());

        var result = app.Restore(5);

        Assert.True(result.IsSucceeded);
        Assert.False(slide.IsRemoved);
        repository.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public void SlideEdit_WhenMissing_ReturnsFailureWithoutUploading()
    {
        var repository = new Mock<ISlideRepository>();
        repository.Setup(x => x.Get(5)).Returns((Slide)null!);
        var uploader = new Mock<IFileUploader>();
        var app = new SlideApplication(repository.Object, uploader.Object);

        var result = app.Edit(new EditSlide { Id = 5 });

        Assert.False(result.IsSucceeded);
        uploader.Verify(x => x.Upload(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void CartService_SetAndGet_ReturnSameCartInstance()
    {
        var service = new CartService();
        var cart = new Cart();
        cart.SetPaymentMethod(2);

        service.Set(cart);

        Assert.Same(cart, service.Get());
    }

    private static CreateProduct ValidProductCommand()
    {
        return new CreateProduct
        {
            Name = "Test Product",
            Code = "SKU-1",
            ShortDescription = "Short description",
            Description = "Full product description",
            Picture = Mock.Of<IFormFile>(),
            PictureAlt = "alt",
            PictureTitle = "title",
            CategoryId = 7,
            Slug = "Test Product",
            Keywords = "test",
            MetaDescription = "SEO description"
        };
    }
}