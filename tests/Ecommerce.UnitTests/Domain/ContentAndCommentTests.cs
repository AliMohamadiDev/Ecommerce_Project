using BlogManagement.Domain.ArticleAgg;
using BlogManagement.Domain.ArticleCategoryAgg;
using CommentManagement.Domain.CommentAgg;
using DiscountManagement.Domain.ColleagueDiscountAgg;
using DiscountManagement.Domain.CustomerDiscountAgg;
using Xunit;

namespace Ecommerce.UnitTests.Domain;

public class ContentAndCommentTests
{
    [Fact]
    public void Article_Edit_UpdatesContentAndKeepsExistingPictureWhenReplacementIsBlank()
    {
        var article = new Article("Old", "Short", "Body", "cover.png", "alt", "title",
            new DateTime(2025, 1, 1), "old", "old-keyword", "old-meta", null, 2);

        article.Edit("New", "New short", "New body", "", "new-alt", "new-title",
            new DateTime(2026, 1, 1), "new", "new-keyword", "new-meta", "canonical", 3);

        Assert.Equal("New", article.Title);
        Assert.Equal("New body", article.Description);
        Assert.Equal("cover.png", article.Picture);
        Assert.Equal("new", article.Slug);
        Assert.Equal(3, article.CategoryId);
        Assert.Equal("canonical", article.CanonicalAddress);
    }

    [Fact]
    public void ArticleCategory_Edit_UpdatesMetadataAndPreservesPictureWhenBlank()
    {
        var category = new ArticleCategory("Old", "cover.png", "alt", "title", "description",
            1, "old", "keywords", "meta", "canonical");

        category.Edit("New", "", "new-alt", "new-title", "new-description",
            2, "new", "new-keywords", "new-meta", "new-canonical");

        Assert.Equal("New", category.Name);
        Assert.Equal("cover.png", category.Picture);
        Assert.Equal(2, category.ShowOrder);
        Assert.Equal("new", category.Slug);
    }

    [Fact]
    public void Comment_ConfirmAndCancel_AreMutuallyExclusive()
    {
        var comment = new Comment("Name", "mail@example.com", "", "Message", 12, 1, 0);

        comment.Confirm();
        Assert.True(comment.IsConfirmed);
        Assert.False(comment.IsCanceled);

        comment.Cancel();
        Assert.False(comment.IsConfirmed);
        Assert.True(comment.IsCanceled);

        comment.Confirm();
        Assert.True(comment.IsConfirmed);
        Assert.False(comment.IsCanceled);
    }

    [Fact]
    public void ColleagueDiscount_CanBeRemovedAndRestored()
    {
        var discount = new ColleagueDiscount(17, 20);

        Assert.False(discount.IsRemoved);
        discount.Remove();
        Assert.True(discount.IsRemoved);
        discount.Restore();
        Assert.False(discount.IsRemoved);
    }

    [Fact]
    public void CustomerDiscount_Edit_ReplacesProductRateDatesAndReason()
    {
        var start = new DateTime(2025, 1, 1);
        var end = new DateTime(2025, 2, 1);
        var discount = new CustomerDiscount(1, 10, start, end, "old");

        discount.Edit(2, 25, start.AddMonths(1), end.AddMonths(1), "new");

        Assert.Equal(2, discount.ProductId);
        Assert.Equal(25, discount.DiscountRate);
        Assert.Equal("new", discount.Reason);
        Assert.Equal(start.AddMonths(1), discount.StartDate);
    }
}