using _0_Framework.Application;
using ShopManagement.Application.Contracts.Product;
using ShopManagement.Domain.ProductAgg;
using ShopManagement.Domain.ProductCategoryAgg;

namespace ShopManagement.Application;

public class ProductApplication : IProductApplication
{
    private readonly IFileUploader _fileUploader;
    private readonly IProductRepository _productRepository;
    private readonly IProductCategoryRepository _productCategoryRepository;

    public ProductApplication(
        IProductRepository productRepository,
        IFileUploader fileUploader,
        IProductCategoryRepository productCategoryRepository)
    {
        _fileUploader = fileUploader;
        _productRepository = productRepository;
        _productCategoryRepository = productCategoryRepository;
    }

    public OperationResult Create(CreateProduct command)
    {
        var result = new OperationResult();

        if (command is null ||
            string.IsNullOrWhiteSpace(command.Name) ||
            string.IsNullOrWhiteSpace(command.Code) ||
            string.IsNullOrWhiteSpace(command.Slug) ||
            string.IsNullOrWhiteSpace(command.ShortDescription) ||
            command.CategoryId <= 0 ||
            command.Picture is null)
            return result.Failed("اطلاعات محصول کامل نیست.");

        var slug = command.Slug.Slugify();
        if (string.IsNullOrWhiteSpace(slug))
            return result.Failed("آدرس محصول معتبر نیست.");

        if (_productRepository.Exists(x =>
                x.Name == command.Name || x.Code == command.Code || x.Slug == slug))
            return result.Failed(ApplicationMessages.DuplicatedRecord);

        var categorySlug = _productCategoryRepository.GetCategorySlugById(command.CategoryId);
        if (string.IsNullOrWhiteSpace(categorySlug))
            return result.Failed(ApplicationMessages.RecordNotFound);

        string picturePath;
        try
        {
            picturePath = _fileUploader.Upload(command.Picture, $"{categorySlug}/{slug}");
        }
        catch (InvalidOperationException exception)
        {
            return result.Failed(exception.Message);
        }

        if (string.IsNullOrWhiteSpace(picturePath))
            return result.Failed("تصویر محصول بارگذاری نشد.");

        var product = new Product(
            command.Name.Trim(),
            command.Code.Trim(),
            command.ShortDescription.Trim(),
            command.Description ?? string.Empty,
            picturePath,
            command.PictureAlt ?? string.Empty,
            command.PictureTitle ?? string.Empty,
            command.CategoryId,
            slug,
            command.Keywords ?? string.Empty,
            command.MetaDescription ?? string.Empty);

        _productRepository.Create(product);
        _productRepository.SaveChanges();
        return result.Succeeded();
    }

    public OperationResult Edit(EditProduct command)
    {
        var result = new OperationResult();
        if (command is null ||
            string.IsNullOrWhiteSpace(command.Name) ||
            string.IsNullOrWhiteSpace(command.Code) ||
            string.IsNullOrWhiteSpace(command.Slug) ||
            string.IsNullOrWhiteSpace(command.ShortDescription) ||
            command.CategoryId <= 0)
            return result.Failed("اطلاعات محصول معتبر نیست.");

        var product = _productRepository.GetProductWithCategory(command.Id);
        if (product is null)
            return result.Failed(ApplicationMessages.RecordNotFound);

        var slug = command.Slug.Slugify();
        if (string.IsNullOrWhiteSpace(slug))
            return result.Failed("آدرس محصول معتبر نیست.");

        if (_productRepository.Exists(x =>
                x.Id != command.Id &&
                (x.Name == command.Name || x.Code == command.Code || x.Slug == slug)))
            return result.Failed(ApplicationMessages.DuplicatedRecord);

        var categorySlug = _productCategoryRepository.GetCategorySlugById(command.CategoryId);
        if (string.IsNullOrWhiteSpace(categorySlug))
            return result.Failed(ApplicationMessages.RecordNotFound);

        var picturePath = string.Empty;
        if (command.Picture is not null)
        {
            try
            {
                picturePath = _fileUploader.Upload(command.Picture, $"{categorySlug}/{slug}");
            }
            catch (InvalidOperationException exception)
            {
                return result.Failed(exception.Message);
            }
        }

        product.Edit(
            command.Name.Trim(),
            command.Code.Trim(),
            command.ShortDescription.Trim(),
            command.Description ?? string.Empty,
            picturePath,
            command.PictureAlt ?? string.Empty,
            command.PictureTitle ?? string.Empty,
            command.CategoryId,
            slug,
            command.Keywords ?? string.Empty,
            command.MetaDescription ?? string.Empty);

        _productRepository.SaveChanges();
        return result.Succeeded();
    }

    public EditProduct GetDetails(long id) => _productRepository.GetDetails(id);

    public List<ProductViewModel> GetProducts() => _productRepository.GetProducts();

    public List<ProductViewModel> Search(ProductSearchModel searchModel)
        => _productRepository.Search(searchModel);
}
