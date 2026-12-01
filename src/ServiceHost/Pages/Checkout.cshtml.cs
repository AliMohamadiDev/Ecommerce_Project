using System.Text.Json;
using System.Globalization;
using _0_Framework.Application.ZarinPal;
using _01_LampshadeQuery.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShopManagement.Application.Contracts.Order;

namespace ServiceHost.Pages;

[Authorize]
public class CheckoutModel : PageModel
{
    public const string CookieName = "cart-items";
    private static readonly JsonSerializerOptions CartJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        MaxDepth = 8
    };

    public Cart Cart { get; private set; } = new();

    private readonly IZarinPalFactory _zarinPalFactory;
    private readonly IOrderApplication _orderApplication;
    private readonly ICartCalculatorService _cartCalculatorService;
    private readonly ILogger<CheckoutModel> _logger;

    public CheckoutModel(
        ICartCalculatorService cartCalculatorService,
        IOrderApplication orderApplication,
        IZarinPalFactory zarinPalFactory,
        ILogger<CheckoutModel> logger)
    {
        _zarinPalFactory = zarinPalFactory;
        _orderApplication = orderApplication;
        _cartCalculatorService = cartCalculatorService;
        _logger = logger;
    }

    public IActionResult OnGet()
    {
        if (!TryReadCart(out var requestedItems))
            return RedirectToPage("/Cart");

        try
        {
            Cart = _cartCalculatorService.ComputeCart(requestedItems);
        }
        catch (ArgumentException)
        {
            Response.Cookies.Delete(CookieName);
            return RedirectToPage("/Cart");
        }

        if (Cart.Items.Count == 0 || Cart.Items.Any(x => !x.IsInStock))
            return RedirectToPage("/Cart");

        return Page();
    }

    public IActionResult OnPostPay(int paymentMethod)
    {
        if (!TryReadCart(out var requestedItems))
            return RedirectToPage("/Cart");

        try
        {
            Cart = _cartCalculatorService.ComputeCart(requestedItems);
        }
        catch (ArgumentException)
        {
            Response.Cookies.Delete(CookieName);
            return RedirectToPage("/Cart");
        }

        if (Cart.Items.Count == 0 || Cart.Items.Any(x => !x.IsInStock))
            return RedirectToPage("/Cart");

        if (paymentMethod != 1 && paymentMethod != 2)
            return BadRequest("Invalid payment method.");

        Cart.SetPaymentMethod(paymentMethod);

        long orderId;
        try
        {
            orderId = _orderApplication.PlaceOrder(Cart);
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogWarning(exception, "Order creation rejected for account {AccountId}",
                User.FindFirst("AccountId")?.Value);
            return RedirectToPage("/Cart");
        }

        if (paymentMethod == 1)
        {
            try
            {
                var paymentResponse = _zarinPalFactory.CreatePaymentRequest(
                    Cart.PayAmount.ToString(CultureInfo.InvariantCulture),
                    "",
                    "",
                    "خرید از فروشگاه",
                    orderId);

                _orderApplication.SetPaymentAuthority(orderId, paymentResponse.Authority);
                return Redirect(
                    $"https://{_zarinPalFactory.Prefix}.zarinpal.com/pg/StartPay/{Uri.EscapeDataString(paymentResponse.Authority)}");
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Could not initialize gateway payment for order {OrderId}", orderId);
                return RedirectToPage(
                    "/PaymentResult",
                    new PaymentResult().Failed(
                        "سفارش ثبت شد، اما شروع پرداخت از درگاه ممکن نشد. شماره سفارش: " + orderId));
            }
        }

        Response.Cookies.Delete(CookieName);
        return RedirectToPage(
            "/PaymentResult",
            new PaymentResult().Succeeded(
                "سفارش شما ثبت شد و برای هماهنگی ارسال با شما تماس گرفته خواهد شد.",
                null));
    }

    private bool TryReadCart(out List<CartItem> items)
    {
        items = new List<CartItem>();
        var raw = Request.Cookies[CookieName];
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        try
        {
            items = JsonSerializer.Deserialize<List<CartItem>>(raw, CartJsonOptions) ?? new List<CartItem>();
            return items.Count > 0;
        }
        catch (JsonException)
        {
            Response.Cookies.Delete(CookieName);
            items = new List<CartItem>();
            return false;
        }
    }
}
