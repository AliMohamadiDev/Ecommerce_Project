using _0_Framework.Application;
using DiscountManagement.Application;
using DiscountManagement.Application.Contracts.ColleagueDiscount;
using DiscountManagement.Application.Contracts.CustomerDiscount;
using DiscountManagement.Domain.ColleagueDiscountAgg;
using DiscountManagement.Domain.CustomerDiscountAgg;
using Moq;
using Xunit;

namespace Ecommerce.UnitTests.Application;

public class DiscountApplicationTests
{
    [Fact]
    public void DefineColleagueDiscount_WhenDuplicateExists_ReturnsFailureWithoutCreating()
    {
        var repository = new Mock<IColleagueDiscountRepository>();
        repository.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<ColleagueDiscount, bool>>>()))
            .Returns(true);
        var app = new ColleagueDiscountApplication(repository.Object);

        var result = app.Define(new DefineColleagueDiscount { ProductId = 10, DiscountRate = 20 });

        Assert.False(result.IsSucceeded);
        repository.Verify(x => x.Create(It.IsAny<ColleagueDiscount>()), Times.Never);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void RemoveColleagueDiscount_MarksExistingDiscountRemoved()
    {
        var discount = new ColleagueDiscount(10, 20);
        var repository = new Mock<IColleagueDiscountRepository>();
        repository.Setup(x => x.Get(1)).Returns(discount);
        var app = new ColleagueDiscountApplication(repository.Object);

        var result = app.Remove(1);

        Assert.True(result.IsSucceeded);
        Assert.True(discount.IsRemoved);
        repository.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public void RestoreColleagueDiscount_WhenMissing_ReturnsFailureWithoutSaving()
    {
        var repository = new Mock<IColleagueDiscountRepository>();
        repository.Setup(x => x.Get(1)).Returns((ColleagueDiscount)null!);
        var app = new ColleagueDiscountApplication(repository.Object);

        var result = app.Restore(1);

        Assert.False(result.IsSucceeded);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void DefineCustomerDiscount_WhenDuplicateExists_ReturnsFailureBeforeDateParsing()
    {
        var repository = new Mock<ICustomerDiscountRepository>();
        repository.Setup(x => x.Exists(It.IsAny<System.Linq.Expressions.Expression<Func<CustomerDiscount, bool>>>()))
            .Returns(true);
        var app = new CustomerDiscountApplication(repository.Object);

        var result = app.Define(new DefineCustomerDiscount { ProductId = 11, DiscountRate = 15 });

        Assert.False(result.IsSucceeded);
        repository.Verify(x => x.Create(It.IsAny<CustomerDiscount>()), Times.Never);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }

    [Fact]
    public void EditCustomerDiscount_WhenMissing_ReturnsFailureWithoutParsingDatesOrSaving()
    {
        var repository = new Mock<ICustomerDiscountRepository>();
        repository.Setup(x => x.Get(77)).Returns((CustomerDiscount)null!);
        var app = new CustomerDiscountApplication(repository.Object);

        var result = app.Edit(new EditCustomerDiscount { Id = 77 });

        Assert.False(result.IsSucceeded);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }
}