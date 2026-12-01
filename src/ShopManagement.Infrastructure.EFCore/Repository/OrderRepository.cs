using _0_Framework.Application;
using _0_Framework.Infrastructure;
using AccountManagement.Infrastructure.EFCore;
using Microsoft.EntityFrameworkCore;
using ShopManagement.Application.Contracts;
using ShopManagement.Application.Contracts.Order;
using ShopManagement.Domain.OrderAgg;

namespace ShopManagement.Infrastructure.EFCore.Repository;

public class OrderRepository : RepositoryBase<long, Order>, IOrderRepository
{
    private const int MaximumOrdersPerPage = 100;

    private readonly ShopContext _shopContext;
    private readonly AccountContext _accountContext;

    public OrderRepository(ShopContext context, AccountContext accountContext) : base(context)
    {
        _shopContext = context;
        _accountContext = accountContext;
    }

    public Order GetWithItems(long id)
        => _shopContext.Orders.Include(x => x.Items).FirstOrDefault(x => x.Id == id)!;

    public double GetAmountBy(long id)
        => _shopContext.Orders
            .Where(x => x.Id == id)
            .Select(x => (double?)x.PayAmount)
            .FirstOrDefault() ?? 0d;

    public List<OrderItemViewModel> GetItems(long orderId)
    {
        var order = _shopContext.Orders
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefault(x => x.Id == orderId);

        if (order is null)
            return new List<OrderItemViewModel>();

        var items = order.Items.Select(x => new OrderItemViewModel
        {
            Id = x.Id,
            Count = x.Count,
            DiscountRate = x.DiscountRate,
            OrderId = x.OrderId,
            ProductId = x.ProductId,
            UnitPrice = x.UnitPrice
        }).ToList();

        var productIds = items.Select(x => x.ProductId).Distinct().ToList();
        var products = _shopContext.Products
            .AsNoTracking()
            .Where(x => productIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Name })
            .ToDictionary(x => x.Id, x => x.Name);

        foreach (var item in items)
            item.Product = products.TryGetValue(item.ProductId, out var name) ? name : "محصول حذف‌شده";

        return items;
    }

    public List<OrderViewModel> Search(OrderSearchModel searchModel)
    {
        searchModel ??= new OrderSearchModel();

        var orders = _shopContext.Orders
            .AsNoTracking()
            .Where(x => x.IsCanceled == searchModel.IsCanceled)
            .Where(x => searchModel.AccountId <= 0 || x.AccountId == searchModel.AccountId)
            .OrderByDescending(x => x.Id)
            .Take(MaximumOrdersPerPage)
            .ToList();

        var accountIds = orders.Select(x => x.AccountId).Distinct().ToList();
        var accounts = _accountContext.Accounts
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Fullname })
            .ToDictionary(x => x.Id, x => x.Fullname);

        return orders.Select(order => new OrderViewModel
        {
            Id = order.Id,
            AccountId = order.AccountId,
            AccountFullname = accounts.TryGetValue(order.AccountId, out var fullname)
                ? fullname
                : "حساب حذف‌شده",
            DiscountAmount = order.DiscountAmount,
            IsCanceled = order.IsCanceled,
            IsPaid = order.IsPaid,
            IssueTrackingNo = order.IssueTrackingNo,
            PayAmount = order.PayAmount,
            PaymentMethodId = order.PaymentMethod,
            PaymentMethod = ShopManagement.Application.Contracts.PaymentMethod.GetBy(order.PaymentMethod)?.Name ?? "نامشخص",
            RefId = order.RefId,
            TotalAmount = order.TotalAmount,
            CreationDate = order.CreationDate.ToFarsi()
        }).ToList();
    }
}
