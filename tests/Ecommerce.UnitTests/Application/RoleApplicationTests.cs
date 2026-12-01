using AccountManagement.Application;
using AccountManagement.Application.Contracts.Role;
using AccountManagement.Domain.RoleAgg;
using Moq;
using Xunit;

namespace Ecommerce.UnitTests.Application;

public class RoleApplicationTests
{
    [Fact]
    public void CreateRole_WhenNameAlreadyExists_ReturnsFailureWithoutPersisting()
    {
        var repository = new Mock<IRoleRepository>();
        repository.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<Role, bool>>>()))
            .Returns(true);
        var app = new RoleApplication(repository.Object);

        var result = app.Create(new CreateRole { Name = "Administrator", Permissions = new List<int> { 1, 2 } });

        Assert.False(result.IsSucceeded);
        repository.Verify(x => x.Create(It.IsAny<Role>()), Times.Never);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void CreateRole_MapsPermissionCodesToDomainPermissions()
    {
        var repository = new Mock<IRoleRepository>();
        repository.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<Role, bool>>>()))
            .Returns(false);
        Role? created = null;
        repository.Setup(x => x.Create(It.IsAny<Role>())).Callback<Role>(role => created = role);
        var app = new RoleApplication(repository.Object);

        var result = app.Create(new CreateRole
        {
            Name = "Content Editor",
            Permissions = new List<int> { 10, 20, 30 }
        });

        Assert.True(result.IsSucceeded);
        Assert.NotNull(created);
        Assert.Equal("Content Editor", created!.Name);
        Assert.Equal(new[] { 10, 20, 30 }, created.Permissions.Select(x => x.Code));
        repository.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public void EditRole_WhenRoleDoesNotExist_ReturnsFailureWithoutSaving()
    {
        var repository = new Mock<IRoleRepository>();
        repository.Setup(x => x.Get(99)).Returns((Role)null!);
        var app = new RoleApplication(repository.Object);

        var result = app.Edit(new EditRole { Id = 99, Name = "Missing", Permissions = new List<int>() });

        Assert.False(result.IsSucceeded);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }
}