using _0_Framework.Application;
using BlogManagement.Application;
using BlogManagement.Application.Contracts.Article;
using BlogManagement.Application.Contracts.ArticleCategory;
using BlogManagement.Domain.ArticleAgg;
using BlogManagement.Domain.ArticleCategoryAgg;
using CommentManagement.Application;
using CommentManagement.Application.Contracts.Comment;
using CommentManagement.Domain.CommentAgg;
using Moq;
using Xunit;

namespace Ecommerce.UnitTests.Application;

public class ContentApplicationTests
{
    [Fact]
    public void CreateArticle_WhenTitleIsDuplicate_FailsBeforeUploadingOrSaving()
    {
        var articles = new Mock<IArticleRepository>();
        articles.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<Article, bool>>>()))
            .Returns(true);
        var uploader = new Mock<IFileUploader>();
        var app = new ArticleApplication(uploader.Object, articles.Object, Mock.Of<IArticleCategoryRepository>());

        var result = app.Create(new CreateArticle { Title = "Duplicate" });

        Assert.False(result.IsSucceeded);
        uploader.Verify(x => x.Upload(It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(), It.IsAny<string>()), Times.Never);
        articles.Verify(x => x.Create(It.IsAny<Article>()), Times.Never);
        articles.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void EditArticle_WhenArticleDoesNotExist_ReturnsFailureWithoutUploading()
    {
        var articles = new Mock<IArticleRepository>();
        articles.Setup(x => x.GetWithCategory(123)).Returns((Article)null!);
        var uploader = new Mock<IFileUploader>();
        var app = new ArticleApplication(uploader.Object, articles.Object, Mock.Of<IArticleCategoryRepository>());

        var result = app.Edit(new EditArticle { Id = 123 });

        Assert.False(result.IsSucceeded);
        uploader.Verify(x => x.Upload(It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(), It.IsAny<string>()), Times.Never);
        articles.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void CreateArticleCategory_WhenNameIsDuplicate_FailsWithoutSaving()
    {
        var categories = new Mock<IArticleCategoryRepository>();
        categories.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<ArticleCategory, bool>>>()))
            .Returns(true);
        var uploader = new Mock<IFileUploader>();
        var app = new ArticleCategoryApplication(categories.Object, uploader.Object);

        var result = app.Create(new CreateArticleCategory { Name = "Existing" });

        Assert.False(result.IsSucceeded);
        uploader.Verify(x => x.Upload(It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(), It.IsAny<string>()), Times.Never);
        categories.Verify(x => x.Create(It.IsAny<ArticleCategory>()), Times.Never);
        categories.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void EditArticleCategory_WhenCategoryDoesNotExist_ReturnsFailure()
    {
        var categories = new Mock<IArticleCategoryRepository>();
        categories.Setup(x => x.Get(456)).Returns((ArticleCategory)null!);
        var app = new ArticleCategoryApplication(categories.Object, Mock.Of<IFileUploader>());

        var result = app.Edit(new EditArticleCategory { Id = 456 });

        Assert.False(result.IsSucceeded);
        categories.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void AddComment_PersistsTheSubmittedCommentAndItsParentReference()
    {
        var comments = new Mock<ICommentRepository>();
        Comment? created = null;
        comments.Setup(x => x.Create(It.IsAny<Comment>())).Callback<Comment>(comment => created = comment);
        var app = new CommentApplication(comments.Object);

        var result = app.Add(new AddComment
        {
            Name = "Reader",
            Email = "reader@example.com",
            Website = "https://example.com",
            Message = "Useful article",
            OwnerRecordId = 12,
            Type = 1,
            ParentId = 5
        });

        Assert.True(result.IsSucceeded);
        Assert.NotNull(created);
        Assert.Equal("Reader", created!.Name);
        Assert.Equal("reader@example.com", created.Email);
        Assert.Equal(12, created.OwnerRecordId);
        Assert.Equal(1, created.Type);
        Assert.Equal(5, created.ParentId);
        comments.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public void ConfirmComment_WhenItDoesNotExist_ReturnsFailureWithoutSaving()
    {
        var comments = new Mock<ICommentRepository>();
        comments.Setup(x => x.Get(999)).Returns((Comment)null!);
        var app = new CommentApplication(comments.Object);

        var result = app.Confirm(999);

        Assert.False(result.IsSucceeded);
        comments.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void CancelComment_UpdatesTheCommentAndPersists()
    {
        var comment = new Comment("Reader", "reader@example.com", "", "Message", 12, 1, 0);
        comment.Confirm();
        var comments = new Mock<ICommentRepository>();
        comments.Setup(x => x.Get(12)).Returns(comment);
        var app = new CommentApplication(comments.Object);

        var result = app.Cancel(12);

        Assert.True(result.IsSucceeded);
        Assert.True(comment.IsCanceled);
        Assert.False(comment.IsConfirmed);
        comments.Verify(x => x.SaveChanges(), Times.Once);
    }
}