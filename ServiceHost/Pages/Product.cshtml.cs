using _01_LampshadeQuery.Contracts.Product;
using CommentManagement.Application.Contracts.Comment;
using CommentManagement.Infrastructure.EFCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ServiceHost.Pages;

public class ProductModel : PageModel
{
    public ProductQueryModel Product { get; private set; } = new();

    private readonly IProductQuery _productQuery;
    private readonly ICommentApplication _commentApplication;

    public ProductModel(IProductQuery productQuery, ICommentApplication commentApplication)
    {
        _productQuery = productQuery;
        _commentApplication = commentApplication;
    }

    public IActionResult OnGet(string id)
    {
        Product = _productQuery.GetProductDetails(id);
        if (Product is null || Product.Id <= 0)
            return NotFound();

        return Page();
    }

    public IActionResult OnPost(AddComment command, string productSlug)
    {
        var product = _productQuery.GetProductDetails(productSlug);
        if (product is null || product.Id <= 0)
            return NotFound();

        command.Website = string.Empty;
        command.OwnerRecordId = product.Id;
        command.Type = CommentType.Product;

        if (command.ParentId > 0 &&
            !(product.Comments ?? new List<_01_LampshadeQuery.Contracts.Comment.CommentQueryModel>())
                .Any(x => x.Id == command.ParentId))
            command.ParentId = 0;

        if (ModelState.IsValid)
            _commentApplication.Add(command);

        return RedirectToPage("/Product", new { Id = productSlug });
    }
}
