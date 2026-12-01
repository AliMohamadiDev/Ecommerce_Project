using _0_Framework.Application;
using Xunit;

namespace Ecommerce.UnitTests.Framework;

public class GenerateSlugTests
{
    [Fact]
    public void Slugify_ConvertsPersianWhitespaceToHyphen()
    {
        Assert.Equal("سلام-دنیا", "سلام دنیا".Slugify());
    }

    [Fact]
    public void Slugify_RemovesDiacriticsAndInvalidPunctuation()
    {
        Assert.Equal("cafe-test", "Café, Test!".Slugify());
    }

    [Fact]
    public void RemoveDiacritics_ReturnsEmptyForWhitespace()
    {
        Assert.Equal(string.Empty, "   ".RemoveDiacritics());
    }

    [Fact]
    public void Slugify_LimitsLongSlugs()
    {
        var slug = new string('a', 150).Slugify();

        Assert.Equal(45, slug.Length);
    }
}