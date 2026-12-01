using _0_Framework.Application;
using Moq;
using ShopManagement.Application;
using ShopManagement.Application.Contracts.Order;
using ShopManagement.Domain.OrderAgg;
using ShopManagement.Domain.Services;
using Xunit;

namespace Ecommerce.UnitTests.Application;

public class OrderApplicationTests
{
    [Fact]
    public void PlaceOrder_RecomputesOrderAmountsFromLineItems()
    {
        var repository = new Mock<IOrderRepository>();
        var auth = new Mock<IAuthHelper>();
        var inventoryAcl = new Mock<IShopInventoryAcl>();
        auth.Setup(x => x.CurrentAccountId()).Returns(7);

        Order? created = null;
        repository.Setup(x => x.Create(It.IsAny<Order>()))
            .Callback<Order>(order => created = order);

        var app = new OrderApplication(repository.Object, auth.Object, inventoryAcl.Object);
        var cart = new Cart
        {
            TotalAmount = 999999,
            DiscountAmount = 0,
            PayAmount = 999999
        };
        cart.SetPaymentMethod(1);
        cart.Items.Add(new CartItem
        {
            Id = 20,
            Count = 2,
            UnitPrice = 100,
            DiscountRate = 10
        });

        app.PlaceOrder(cart);

        Assert.NotNull(created);
        Assert.Equal(7, created!.AccountId);
        Assert.Equal(200, created.TotalAmount);
        Assert.Equal(20, created.DiscountAmount);
        Assert.Equal(180, created.PayAmount);
        Assert.Single(created.Items);
        Assert.Equal(20, created.Items[0].ProductId);
        repository.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public void PlaceOrder_RejectsEmptyCart()
    {
        var app = new OrderApplication(
            Mock.Of<IOrderRepository>(),
            Mock.Of<IAuthHelper>(),
            Mock.Of<IShopInventoryAcl>());

        Assert.Throws<InvalidOperationException>(() => app.PlaceOrder(new Cart()));
    }

    [Fact]
    public void PaymentSucceeded_IsIdempotentForRepeatedSuccessfulCallback()
    {
        var order = new Order(5, 1, 200, 20, 180);
        order.SetPaymentAuthority("authority");
        order.AddItem(new OrderItem(20, 2, 100, 10));

        var repository = new Mock<IOrderRepository>();
        repository.Setup(x => x.GetWithItems(55)).Returns(order);

        var acl = new Mock<IShopInventoryAcl>();
        acl.Setup(x => x.ReduceFromInventory(It.IsAny<List<OrderItem>>())).Returns(true);

        var app = new OrderApplication(repository.Object, Mock.Of<IAuthHelper>(), acl.Object);

        var firstTrackingNumber = app.PaymentSucceeded(55, 9001, "authority");
        var secondTrackingNumber = app.PaymentSucceeded(55, 9001, "authority");

        Assert.False(string.IsNullOrWhiteSpace(firstTrackingNumber));
        Assert.Equal(firstTrackingNumber, secondTrackingNumber);
        acl.Verify(x => x.ReduceFromInventory(It.IsAny<List<OrderItem>>()), Times.Once);
        repository.Verify(x => x.SaveChanges(), Times.Once);
    }

    [Fact]
    public void PaymentSucceeded_WithWrongAuthorityDoesNotReduceInventory()
    {
        var order = new Order(5, 1, 200, 0, 200);
        order.SetPaymentAuthority("expected");
        order.AddItem(new OrderItem(20, 2, 100, 0));

        var repository = new Mock<IOrderRepository>();
        repository.Setup(x => x.GetWithItems(55)).Returns(order);
        var acl = new Mock<IShopInventoryAcl>();

        var app = new OrderApplication(repository.Object, Mock.Of<IAuthHelper>(), acl.Object);

        var trackingNumber = app.PaymentSucceeded(55, 9001, "untrusted");

        Assert.Equal(string.Empty, trackingNumber);
        Assert.False(order.IsPaid);
        acl.Verify(x => x.ReduceFromInventory(It.IsAny<List<OrderItem>>()), Times.Never);
        repository.Verify(x => x.SaveChanges(), Times.Never);
    }
}