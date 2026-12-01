using _01_LampshadeQuery.Contracts.Article;
using _01_LampshadeQuery.Contracts.ArticleCategory;
using CommentManagement.Application.Contracts.Comment;
using CommentManagement.Infrastructure.EFCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ServiceHost.Pages;

public class ArticleModel : PageModel
{
    public ArticleQueryModel Article { get; private set; } = new();
    public List<ArticleQueryModel> LatestArticles { get; private set; } = new();
    public List<ArticleCategoryQueryModel> ArticleCategories { get; private set; } = new();

    private readonly IArticleQuery _articleQuery;
    private readonly ICommentApplication _commentApplication;
    private readonly IArticleCategoryQuery _articleCategoryQuery;

    public ArticleModel(
        IArticleQuery articleQuery,
        IArticleCategoryQuery articleCategoryQuery,
        ICommentApplication commentApplication)
    {
        _articleQuery = articleQuery;
        _commentApplication = commentApplication;
        _articleCategoryQuery = articleCategoryQuery;
    }

    public IActionResult OnGet(string id)
    {
        var article = _articleQuery.GetArticleDetails(id);
        if (article is null)
            return NotFound();

        Article = article;
        LatestArticles = _articleQuery.LatestArticles();
        ArticleCategories = _articleCategoryQuery.GetArticleCategories();
        return Page();
    }

    public IActionResult OnPost(AddComment command, string articleSlug)
    {
        var article = _articleQuery.GetArticleDetails(articleSlug);
        if (article is null)
            return NotFound();

        // Never trust the owner id or comment type posted by the browser.
        command.OwnerRecordId = article.Id;
        command.Type = CommentType.Article;

        if (command.ParentId > 0 &&
            !(article.Comments ?? new List<_01_LampshadeQuery.Contracts.Comment.CommentQueryModel>())
                .Any(x => x.Id == command.ParentId))
            command.ParentId = 0;

        if (ModelState.IsValid)
            _commentApplication.Add(command);

        return RedirectToPage("/Article", new { Id = articleSlug });
    }
}
