using AccountManagement.Domain.AccountAgg;
using AccountManagement.Domain.RoleAgg;
using Xunit;

namespace Ecommerce.UnitTests.Domain;

public class AccountAndRoleTests
{
    [Fact]
    public void Account_WhenCreatedWithPublicRole_UsesCustomerRole()
    {
        var account = new Account("Test User", "test", "hash", "09120000000", 0, "profile.png");

        Assert.Equal(2, account.RoleId);
        Assert.Equal("Test User", account.Fullname);
        Assert.Equal("test", account.Username);
    }

    [Fact]
    public void Account_Edit_UpdatesProfileAndPreservesPictureWhenNoNewPictureProvided()
    {
        var account = new Account("Old", "old", "hash", "09120000000", 2, "old.png");

        account.Edit("New", "new", "09121111111", 3, " ");

        Assert.Equal("New", account.Fullname);
        Assert.Equal("new", account.Username);
        Assert.Equal("09121111111", account.Mobile);
        Assert.Equal(3, account.RoleId);
        Assert.Equal("old.png", account.ProfilePhoto);
    }

    [Fact]
    public void Account_ChangePassword_ReplacesStoredHash()
    {
        var account = new Account("Name", "user", "old-hash", "09120000000", 2, "profile.png");

        account.ChangePassword("new-hash");

        Assert.Equal("new-hash", account.Password);
    }

    [Fact]
    public void Role_Edit_ReplacesNameAndPermissions()
    {
        var original = new Permission(1, "Read");
        var replacement = new Permission(2, "Write");
        var role = new Role("Reader", new List<Permission> { original });

        role.Edit("Editor", new List<Permission> { replacement });

        Assert.Equal("Editor", role.Name);
        Assert.Single(role.Permissions);
        Assert.Same(replacement, role.Permissions[0]);
    }

    [Fact]
    public void Permission_StoresCodeAndOptionalName()
    {
        var unnamed = new Permission(7);
        var named = new Permission(8, "Manage");

        Assert.Equal(7, unnamed.Code);
        Assert.Equal(8, named.Code);
        Assert.Equal("Manage", named.Name);
    }
}