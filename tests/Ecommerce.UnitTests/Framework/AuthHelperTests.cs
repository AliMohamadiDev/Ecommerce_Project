using System.Security.Claims;
using _0_Framework.Application;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Ecommerce.UnitTests.Framework;

public class AuthHelperTests
{
    [Fact]
    public void AnonymousContext_ReturnsSafeEmptyIdentityAndPermissions()
    {
        var helper = new AuthHelper(new HttpContextAccessor { HttpContext = new DefaultHttpContext() });

        Assert.False(helper.IsAuthenticated());
        Assert.Equal(string.Empty, helper.CurrentAccountRole());
        Assert.Equal(0, helper.CurrentAccountId());
        Assert.Empty(helper.GetPermissions());
        Assert.Equal(0, helper.CurrentAccountInfo().Id);
    }

    [Fact]
    public void AuthenticatedClaims_AreMappedToCurrentAccountInformation()
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("AccountId", "42"),
            new Claim(ClaimTypes.Name, "Test user"),
            new Claim(ClaimTypes.Role, "3"),
            new Claim("Username", "tester"),
            new Claim("Permissions", "[10,20,30]"),
            new Claim("ProfilePhoto", "avatar.png")
        }, "test"));
        var helper = new AuthHelper(new HttpContextAccessor { HttpContext = context });

        Assert.True(helper.IsAuthenticated());
        Assert.Equal("3", helper.CurrentAccountRole());
        Assert.Equal(42, helper.CurrentAccountId());
        Assert.Equal(new[] { 10, 20, 30 }, helper.GetPermissions());

        var account = helper.CurrentAccountInfo();
        Assert.Equal(42, account.Id);
        Assert.Equal(3, account.RoleId);
        Assert.Equal("tester", account.Username);
        Assert.Equal("Test user", account.Fullname);
        Assert.Equal("avatar.png", account.ProfilePhoto);
    }

    [Fact]
    public void GetPermissions_WhenClaimContainsMalformedJson_ReturnsEmptyList()
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("Permissions", "{ invalid json ]")
        }, "test"));
        var helper = new AuthHelper(new HttpContextAccessor { HttpContext = context });

        Assert.Empty(helper.GetPermissions());
    }

    [Fact]
    public void InvalidAccountIdClaim_DoesNotThrowAndReturnsZero()
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("AccountId", "not-a-number")
        }, "test"));
        var helper = new AuthHelper(new HttpContextAccessor { HttpContext = context });

        Assert.Equal(0, helper.CurrentAccountId());
        Assert.Equal(0, helper.CurrentAccountInfo().Id);
    }
}