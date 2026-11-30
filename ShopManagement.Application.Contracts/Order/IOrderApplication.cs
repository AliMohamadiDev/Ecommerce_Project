namespace ShopManagement.Application.Contracts.Order;

public interface IOrderApplication
{
    void Cancel(long id);
    long PlaceOrder(Cart cart);
    double GetAmountBy(long id);
    List<OrderItemViewModel> GetItems(long orderId);
    string PaymentSucceeded(long orderId, long refId);
    string PaymentSucceeded(long orderId, long refId, string authority);
    void SetPaymentAuthority(long orderId, string authority);
    string GetPaymentAuthority(long orderId);
    List<OrderViewModel> Search(OrderSearchModel searchModel);
}
