using _0_Framework.Application;
using _01_LampshadeQuery.Contracts.Article;
using _01_LampshadeQuery.Contracts.Comment;
using BlogManagement.Infrastructure.EFCore;
using CommentManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;

namespace _01_LampshadeQuery.Query;

public class ArticleQuery : IArticleQuery
{
    private const int MaximumLatestArticles = 6;
    private const int MaximumDisplayedComments = 100;

    private readonly BlogContext _blogContext;
    private readonly CommentContext _commentContext;

    public ArticleQuery(BlogContext blogContext, CommentContext commentContext)
    {
        _blogContext = blogContext;
        _commentContext = commentContext;
    }

    public List<ArticleQueryModel> LatestArticles()
    {
        return _blogContext.Articles
            .AsNoTracking()
            .Where(x => x.PublishDate <= DateTime.Now)
            .OrderByDescending(x => x.PublishDate)
            .Take(MaximumLatestArticles)
            .Select(x => new ArticleQueryModel
            {
                Title = x.Title,
                Slug = x.Slug,
                Picture = x.Picture,
                PictureAlt = x.PictureAlt,
                PictureTitle = x.PictureTitle,
                PublishDate = x.PublishDate.ToFarsi(),
                ShortDescription = x.ShortDescription
            })
            .ToList();
    }

    public ArticleQueryModel? GetArticleDetails(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return null;

        var article = _blogContext.Articles
            .AsNoTracking()
            .Where(x => x.PublishDate <= DateTime.Now)
            .Select(x => new ArticleQueryModel
            {
                Id = x.Id,
                Title = x.Title,
                CategoryId = x.CategoryId,
                CategorySlug = x.Category.Slug,
                CategoryName = x.Category.Name,
                Slug = x.Slug,
                CanonicalAddress = x.CanonicalAddress,
                Description = x.Description,
                Keywords = x.Keywords,
                MetaDescription = x.MetaDescription,
                Picture = x.Picture,
                PictureAlt = x.PictureAlt,
                PictureTitle = x.PictureTitle,
                PublishDate = x.PublishDate.ToFarsi(),
                ShortDescription = x.ShortDescription
            })
            .FirstOrDefault(x => x.Slug == slug);

        if (article is null)
            return null;

        article.keywordList = string.IsNullOrWhiteSpace(article.Keywords)
            ? new List<string>()
            : article.Keywords.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        var comments = _commentContext.Comments
            .AsNoTracking()
            .Where(x => !x.IsCanceled &&
                        x.IsConfirmed &&
                        x.Type == CommentType.Article &&
                        x.OwnerRecordId == article.Id)
            .OrderByDescending(x => x.Id)
            .Take(MaximumDisplayedComments)
            .Select(x => new CommentQueryModel
            {
                Id = x.Id,
                Message = x.Message,
                Name = x.Name,
                ParentId = x.ParentId,
                CreationDate = x.CreationDate.ToFarsi()
            })
            .ToList();

        foreach (var comment in comments.Where(x => x.ParentId > 0))
            comment.ParentName = comments.FirstOrDefault(x => x.Id == comment.ParentId)?.Name ?? string.Empty;

        article.Comments = comments;
        return article;
    }
}
