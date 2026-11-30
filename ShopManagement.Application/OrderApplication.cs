using _0_Framework.Application;
using ShopManagement.Application.Contracts.Order;
using ShopManagement.Domain.OrderAgg;
using ShopManagement.Domain.Services;

namespace ShopManagement.Application;

public class OrderApplication : IOrderApplication
{
    private readonly IAuthHelper _authHelper;
    private readonly IOrderRepository _orderRepository;
    private readonly IShopInventoryAcl _shopInventoryAcl;

    public OrderApplication(
        IOrderRepository orderRepository,
        IAuthHelper authHelper,
        IShopInventoryAcl shopInventoryAcl)
    {
        _authHelper = authHelper;
        _orderRepository = orderRepository;
        _shopInventoryAcl = shopInventoryAcl;
    }

    public void Cancel(long id)
    {
        var order = _orderRepository.Get(id);
        if (order is null)
            throw new InvalidOperationException("Order not found.");

        order.Cancel();
        _orderRepository.SaveChanges();
    }

    public long PlaceOrder(Cart cart)
    {
        if (cart is null || cart.Items is null || cart.Items.Count == 0)
            throw new InvalidOperationException("An empty cart cannot be ordered.");

        if (cart.PaymentMethod is not (1 or 2))
            throw new InvalidOperationException("Invalid payment method.");

        if (cart.Items.Any(x => x.Id <= 0 || x.Count <= 0 || x.UnitPrice < 0 ||
                                x.DiscountRate is < 0 or > 100))
            throw new InvalidOperationException("Cart contains an invalid product, quantity or price.");

        var currentAccountId = _authHelper.CurrentAccountId();
        if (currentAccountId <= 0)
            throw new InvalidOperationException("Authentication is required to create an order.");

        // Derive every total from server-side item values rather than trusting Cart totals.
        var totalAmount = cart.Items.Sum(x => x.UnitPrice * x.Count);
        var discountAmount = cart.Items.Sum(x =>
            (x.UnitPrice * x.Count * x.DiscountRate) / 100d);
        var payAmount = totalAmount - discountAmount;

        var order = new Order(
            currentAccountId,
            cart.PaymentMethod,
            totalAmount,
            discountAmount,
            payAmount);

        foreach (var cartItem in cart.Items)
            order.AddItem(new OrderItem(
                cartItem.Id,
                cartItem.Count,
                cartItem.UnitPrice,
                cartItem.DiscountRate));

        _orderRepository.Create(order);
        _orderRepository.SaveChanges();
        return order.Id;
    }

    public double GetAmountBy(long id) => _orderRepository.GetAmountBy(id);

    public List<OrderItemViewModel> GetItems(long orderId) => _orderRepository.GetItems(orderId);

    public void SetPaymentAuthority(long orderId, string authority)
    {
        var order = _orderRepository.Get(orderId);
        if (order is null)
            throw new InvalidOperationException("Order not found.");

        order.SetPaymentAuthority(authority);
        _orderRepository.SaveChanges();
    }

    public string GetPaymentAuthority(long orderId)
    {
        var order = _orderRepository.Get(orderId);
        return order?.PaymentAuthority ?? string.Empty;
    }

    public string PaymentSucceeded(long orderId, long refId)
        => CompletePayment(orderId, refId, null);

    public string PaymentSucceeded(long orderId, long refId, string authority)
        => CompletePayment(orderId, refId, authority);

    private string CompletePayment(long orderId, long refId, string? authority)
    {
        var order = _orderRepository.GetWithItems(orderId);
        if (order is null || order.IsCanceled)
            return string.Empty;

        if (order.IsPaid)
            return order.RefId == refId ? order.IssueTrackingNo ?? string.Empty : string.Empty;

        try
        {
            order.PaymentSucceeded(refId, authority);
        }
        catch (InvalidOperationException)
        {
            return string.Empty;
        }

        // Inventory persists all lines in its own DbContext. The order is saved only
        // after the entire inventory operation reports success.
        if (!_shopInventoryAcl.ReduceFromInventory(order.Items))
            return string.Empty;

        var issueTrackingNo = CodeGenerator.Generate("S");
        order.SetIssueTrackingNo(issueTrackingNo);
        _orderRepository.SaveChanges();
        return issueTrackingNo;
    }

    public List<OrderViewModel> Search(OrderSearchModel searchModel)
        => _orderRepository.Search(searchModel);
}
