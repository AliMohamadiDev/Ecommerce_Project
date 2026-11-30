using _0_Framework.Domain;

namespace ShopManagement.Domain.OrderAgg;

public class Order : EntityBase
{
    public long AccountId { get; private set; }
    public int PaymentMethod { get; private set; }
    public double TotalAmount { get; private set; }
    public double DiscountAmount { get; private set; }
    public double PayAmount { get; private set; }
    public bool IsPaid { get; private set; }
    public bool IsCanceled { get; private set; }
    public string? IssueTrackingNo { get; private set; }
    public long RefId { get; private set; }
    public string? PaymentAuthority { get; private set; }
    public List<OrderItem> Items { get; private set; } = new();

    protected Order()
    {
    }

    public Order(long accountId, int paymentMethod, double totalAmount, double discountAmount, double payAmount)
    {
        if (accountId <= 0)
            throw new ArgumentOutOfRangeException(nameof(accountId));
        if (paymentMethod is not (1 or 2))
            throw new ArgumentOutOfRangeException(nameof(paymentMethod));
        if (totalAmount < 0 || discountAmount < 0 || payAmount < 0 || discountAmount > totalAmount)
            throw new ArgumentOutOfRangeException(nameof(totalAmount));

        AccountId = accountId;
        PaymentMethod = paymentMethod;
        TotalAmount = totalAmount;
        DiscountAmount = discountAmount;
        PayAmount = payAmount;
        IsPaid = false;
        IsCanceled = false;
        RefId = 0;
        Items = new List<OrderItem>();
    }

    public bool PaymentSucceeded(long refId, string? authority = null)
    {
        if (IsPaid)
            return false;

        if (IsCanceled)
            throw new InvalidOperationException("A cancelled order cannot be paid.");

        if (PaymentMethod == 1 &&
            (string.IsNullOrWhiteSpace(PaymentAuthority) ||
             !string.Equals(PaymentAuthority, authority, StringComparison.Ordinal)))
            throw new InvalidOperationException("Payment authority does not belong to this order.");

        if (PaymentMethod == 2 && !string.IsNullOrWhiteSpace(authority))
            throw new InvalidOperationException("Cash orders cannot use a gateway authority.");

        IsPaid = true;
        RefId = refId;
        return true;
    }

    public void SetPaymentAuthority(string authority)
    {
        if (PaymentMethod != 1)
            throw new InvalidOperationException("A gateway authority can only be assigned to online orders.");

        if (IsPaid || IsCanceled)
            throw new InvalidOperationException("Payment cannot be initiated for this order.");

        if (string.IsNullOrWhiteSpace(authority))
            throw new ArgumentException("Payment authority is required.", nameof(authority));

        if (!string.IsNullOrWhiteSpace(PaymentAuthority) &&
            !string.Equals(PaymentAuthority, authority, StringComparison.Ordinal))
            throw new InvalidOperationException("A different payment attempt is already associated with this order.");

        PaymentAuthority = authority;
    }

    public void SetIssueTrackingNo(string number)
    {
        if (string.IsNullOrWhiteSpace(number))
            throw new ArgumentException("Issue tracking number is required.", nameof(number));

        IssueTrackingNo = number;
    }

    public void Cancel()
    {
        if (IsPaid)
            throw new InvalidOperationException("A paid order cannot be cancelled without a refund.");

        IsCanceled = true;
    }

    public void AddItem(OrderItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Items.Add(item);
    }
}
