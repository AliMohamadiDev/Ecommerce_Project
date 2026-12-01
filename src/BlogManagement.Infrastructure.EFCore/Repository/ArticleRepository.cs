using _0_Framework.Application;
using _0_Framework.Infrastructure;
using BlogManagement.Application.Contracts.Article;
using BlogManagement.Domain.ArticleAgg;
using Microsoft.EntityFrameworkCore;

namespace BlogManagement.Infrastructure.EFCore.Repository;

public class ArticleRepository : RepositoryBase<long, Article>, IArticleRepository
{
    private const int MaximumArticlesPerPage = 100;
    private readonly BlogContext _blogContext;

    public ArticleRepository(BlogContext context) : base(context)
    {
        _blogContext = context;
    }

    public EditArticle GetDetails(long id)
    {
        var article = _blogContext.Articles
            .AsNoTracking()
            .FirstOrDefault(x => x.Id == id);

        if (article is null)
            return new EditArticle();

        return new EditArticle
        {
            Id = article.Id,
            CanonicalAddress = article.CanonicalAddress,
            CategoryId = article.CategoryId,
            Description = article.Description,
            Keywords = article.Keywords,
            MetaDescription = article.MetaDescription,
            PictureAlt = article.PictureAlt,
            PictureTitle = article.PictureTitle,
            PublishDate = article.PublishDate.ToFarsi(),
            ShortDescription = article.ShortDescription,
            Slug = article.Slug,
            Title = article.Title
        };
    }

    public Article GetWithCategory(long id)
        => _blogContext.Articles.Include(x => x.Category).FirstOrDefault(x => x.Id == id)!;

    public List<ArticleViewModel> Search(ArticleSearchModel searchModel)
    {
        searchModel ??= new ArticleSearchModel();

        var query = _blogContext.Articles
            .AsNoTracking()
            .Include(x => x.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchModel.Title))
        {
            var title = searchModel.Title.Trim();
            query = query.Where(x => x.Title.Contains(title));
        }

        if (searchModel.CategoryId > 0)
            query = query.Where(x => x.CategoryId == searchModel.CategoryId);

        var articles = query
            .OrderByDescending(x => x.Id)
            .Take(MaximumArticlesPerPage)
            .ToList();

        return articles.Select(x => new ArticleViewModel
        {
            Id = x.Id,
            Category = x.Category.Name,
            CategoreyId = x.CategoryId,
            Picture = x.Picture,
            PublishDate = x.PublishDate.ToFarsi(),
            ShortDescription = x.ShortDescription.Length > 50
                ? x.ShortDescription[..50] + "..."
                : x.ShortDescription,
            Title = x.Title
        }).ToList();
    }
}
