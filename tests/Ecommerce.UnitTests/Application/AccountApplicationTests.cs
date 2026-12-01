using _0_Framework.Application;
using AccountManagement.Application;
using AccountManagement.Application.Contracts.Account;
using AccountManagement.Domain.AccountAgg;
using AccountManagement.Domain.RoleAgg;
using Moq;
using Xunit;

namespace Ecommerce.UnitTests.Application;

public class AccountApplicationTests
{
    [Fact]
    public void RegisterPublic_RejectsPasswordConfirmationMismatchBeforeSideEffects()
    {
        var accounts = new Mock<IAccountRepository>();
        var uploader = new Mock<IFileUploader>();
        var hasher = new Mock<IPasswordHasher>();
        var auth = new Mock<IAuthHelper>();
        var roles = new Mock<IRoleRepository>();
        var app = new AccountApplication(accounts.Object, uploader.Object, hasher.Object, auth.Object, roles.Object);

        var result = app.RegisterPublic(new RegisterAccount
        {
            Fullname = "Test",
            Username = "test",
            Password = "one",
            RePassword = "two",
            Mobile = "09120000000"
        });

        Assert.False(result.IsSucceeded);
        accounts.Verify(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<Account, bool>>>()), Times.Never);
        hasher.Verify(x => x.Hash(It.IsAny<string>()), Times.Never);
        uploader.Verify(x => x.Upload(It.IsAny<Microsoft.AspNetCore.Http.IFormFile>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void RegisterPublic_OverridesClientRoleAndCreatesNormalCustomer()
    {
        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<Account, bool>>>()))
            .Returns(false);
        var uploader = new Mock<IFileUploader>();
        uploader.Setup(x => x.Upload(null!, "profilePhotos")).Returns("profile.png");
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(x => x.Hash("password")).Returns("hashed-password");

        Account? created = null;
        accounts.Setup(x => x.Create(It.IsAny<Account>())).Callback<Account>(account => created = account);

        var app = new AccountApplication(accounts.Object, uploader.Object, hasher.Object,
            Mock.Of<IAuthHelper>(), Mock.Of<IRoleRepository>());

        var result = app.RegisterPublic(new RegisterAccount
        {
            Fullname = "Customer",
            Username = "customer",
            Password = "password",
            RePassword = "password",
            Mobile = "09120000000",
            RoleId = 1
        });

        Assert.True(result.IsSucceeded);
        Assert.NotNull(created);
        Assert.Equal(2, created!.RoleId);
        Assert.Equal("hashed-password", created.Password);
        Assert.Equal("profile.png", created.ProfilePhoto);
        accounts.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WhenAccountDoesNotExist_ReturnsFailureWithoutSigningIn()
    {
        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(x => x.GetBy("missing")).Returns((Account)null!);
        var auth = new Mock<IAuthHelper>();
        var app = new AccountApplication(accounts.Object, Mock.Of<IFileUploader>(),
            Mock.Of<IPasswordHasher>(), auth.Object, Mock.Of<IRoleRepository>());

        var result = await app.LoginAsync(new Login { Username = "missing", Password = "password" });

        Assert.False(result.IsSucceeded);
        auth.Verify(x => x.SignInAsync(It.IsAny<AuthViewModel>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WhenPasswordIsInvalid_ReturnsFailureWithoutSigningIn()
    {
        var account = new Account("Customer", "customer", "stored-hash", "09120000000", 2, "profile.png");
        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(x => x.GetBy("customer")).Returns(account);
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(x => x.Check("stored-hash", "wrong")).Returns((false, false));
        var auth = new Mock<IAuthHelper>();
        var app = new AccountApplication(accounts.Object, Mock.Of<IFileUploader>(), hasher.Object,
            auth.Object, Mock.Of<IRoleRepository>());

        var result = await app.LoginAsync(new Login { Username = "customer", Password = "wrong" });

        Assert.False(result.IsSucceeded);
        auth.Verify(x => x.SignInAsync(It.IsAny<AuthViewModel>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WhenCredentialsAreValid_SignsInWithRolePermissions()
    {
        var account = new Account("Customer", "customer", "stored-hash", "09120000000", 2, "profile.png");
        var accounts = new Mock<IAccountRepository>();
        accounts.Setup(x => x.GetBy("customer")).Returns(account);
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(x => x.Check("stored-hash", "password")).Returns((true, false));
        var roles = new Mock<IRoleRepository>();
        roles.Setup(x => x.Get(2)).Returns(new Role("Customer", new List<Permission> { new(10), new(20) }));
        var auth = new Mock<IAuthHelper>();
        auth.Setup(x => x.SignInAsync(It.IsAny<AuthViewModel>())).Returns(Task.CompletedTask);
        var app = new AccountApplication(accounts.Object, Mock.Of<IFileUploader>(), hasher.Object, auth.Object, roles.Object);

        var result = await app.LoginAsync(new Login { Username = "customer", Password = "password" });

        Assert.True(result.IsSucceeded);
        auth.Verify(x => x.SignInAsync(It.Is<AuthViewModel>(model =>
            model.Permissions.SequenceEqual(new[] { 10, 20 }) && model.Username == "customer")), Times.Once);
    }

    [Fact]
    public void ChangePassword_WhenConfirmationDiffers_DoesNotHashOrPersist()
    {
        var accounts = new Mock<IAccountRepository>();
        var account = new Account("Customer", "customer", "hash", "09120000000", 2, "profile.png");
        accounts.Setup(x => x.Get(1)).Returns(account);
        var hasher = new Mock<IPasswordHasher>();
        var app = new AccountApplication(accounts.Object, Mock.Of<IFileUploader>(), hasher.Object,
            Mock.Of<IAuthHelper>(), Mock.Of<IRoleRepository>());

        var result = app.ChangePassword(new ChangePassword { Id = 1, Password = "new", RePassword = "other" });

        Assert.False(result.IsSucceeded);
        hasher.Verify(x => x.Hash(It.IsAny<string>()), Times.Never);
        accounts.Verify(x => x.SaveChanges(), Times.Never);
    }
}