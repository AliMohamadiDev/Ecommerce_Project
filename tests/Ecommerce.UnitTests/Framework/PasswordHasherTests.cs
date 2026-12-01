using _0_Framework.Application;
using Microsoft.Extensions.Options;
using Xunit;

namespace Ecommerce.UnitTests.Framework;

public class PasswordHasherTests
{
    [Fact]
    public void HashAndCheck_VerifiesCorrectPasswordAndRejectsWrongPassword()
    {
        var hasher = new PasswordHasher(Options.Create(new HashingOptions { Iterations = 10_000 }));

        var hash = hasher.Hash("correct horse battery staple");

        Assert.NotEqual("correct horse battery staple", hash);
        Assert.True(hasher.Check(hash, "correct horse battery staple").Verified);
        Assert.False(hasher.Check(hash, "wrong password").Verified);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("0.invalid.invalid")]
    [InlineData("10000.YWJj.ZGVm")]
    public void Check_MalformedHashReturnsFalseWithoutThrowing(string hash)
    {
        var hasher = new PasswordHasher(Options.Create(new HashingOptions { Iterations = 10_000 }));

        var result = hasher.Check(hash, "password");

        Assert.False(result.Verified);
        Assert.False(result.NeedsUpgrade);
    }

    [Fact]
    public void Check_IdentifiesHashesThatNeedAnIterationUpgrade()
    {
        var oldHasher = new PasswordHasher(Options.Create(new HashingOptions { Iterations = 10_000 }));
        var currentHasher = new PasswordHasher(Options.Create(new HashingOptions { Iterations = 20_000 }));
        var oldHash = oldHasher.Hash("password");

        var result = currentHasher.Check(oldHash, "password");

        Assert.True(result.Verified);
        Assert.True(result.NeedsUpgrade);
    }
}