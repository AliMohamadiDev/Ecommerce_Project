using ShopManagement.Domain.OrderAgg;
using Xunit;

namespace Ecommerce.UnitTests.Domain;

public class OrderTests
{
    [Fact]
    public void OnlineOrder_RequiresMatchingAuthorityAndCanBePaidOnlyOnce()
    {
        var order = new Order(42, 1, 1000, 100, 900);
        order.SetPaymentAuthority("authority-42");

        Assert.Throws<InvalidOperationException>(() => order.PaymentSucceeded(7001, "other-authority"));

        Assert.True(order.PaymentSucceeded(7001, "authority-42"));
        Assert.False(order.PaymentSucceeded(7001, "authority-42"));
        Assert.Equal(7001, order.RefId);
        Assert.True(order.IsPaid);
    }

    [Fact]
    public void CashOrder_CannotUseGatewayAuthority()
    {
        var order = new Order(42, 2, 1000, 0, 1000);

        Assert.Throws<InvalidOperationException>(() => order.SetPaymentAuthority("gateway"));
        Assert.Throws<InvalidOperationException>(() => order.PaymentSucceeded(123, "gateway"));
        Assert.True(order.PaymentSucceeded(123));
    }

    [Fact]
    public void CancelledOrder_CannotBePaid()
    {
        var order = new Order(42, 2, 100, 0, 100);
        order.Cancel();

        Assert.Throws<InvalidOperationException>(() => order.PaymentSucceeded(123));
        Assert.True(order.IsCanceled);
        Assert.False(order.IsPaid);
    }

    [Fact]
    public void PaidOrder_CannotBeCancelled()
    {
        var order = new Order(42, 1, 100, 0, 100);
        order.SetPaymentAuthority("authority");
        order.PaymentSucceeded(123, "authority");

        Assert.Throws<InvalidOperationException>(() => order.Cancel());
        Assert.False(order.IsCanceled);
    }

    [Fact]
    public void Order_RejectsInvalidAccountPaymentMethodAndAmounts()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Order(0, 1, 10, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Order(1, 3, 10, 0, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Order(1, 1, 10, 11, 0));
    }

    [Fact]
    public void OrderItem_StoresProductQuantityPriceAndDiscount()
    {
        var item = new OrderItem(9, 3, 120, 15);

        Assert.Equal(9, item.ProductId);
        Assert.Equal(3, item.Count);
        Assert.Equal(120, item.UnitPrice);
        Assert.Equal(15, item.DiscountRate);
    }

    [Fact]
    public void TrackingNumber_MustNotBeBlank()
    {
        var order = new Order(42, 2, 100, 0, 100);

        Assert.Throws<ArgumentException>(() => order.SetIssueTrackingNo(" "));
        order.SetIssueTrackingNo("S123");
        Assert.Equal("S123", order.IssueTrackingNo);
    }
}