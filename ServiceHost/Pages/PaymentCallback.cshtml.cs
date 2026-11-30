using System.Globalization;
using _0_Framework.Application.ZarinPal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShopManagement.Application.Contracts.Order;

namespace ServiceHost.Pages;

public class PaymentCallbackModel : PageModel
{
    private readonly IZarinPalFactory _zarinPalFactory;
    private readonly IOrderApplication _orderApplication;
    private readonly ILogger<PaymentCallbackModel> _logger;

    public PaymentCallbackModel(
        IZarinPalFactory zarinPalFactory,
        IOrderApplication orderApplication,
        ILogger<PaymentCallbackModel> logger)
    {
        _zarinPalFactory = zarinPalFactory;
        _orderApplication = orderApplication;
        _logger = logger;
    }

    public IActionResult OnGet(long oId, string? authority, string? status)
    {
        var failedResult = new PaymentResult().Failed("پرداخت ناموفق بود.");

        if (oId <= 0 || string.IsNullOrWhiteSpace(authority))
            return RedirectToPage("/PaymentResult", failedResult);

        var expectedAuthority = _orderApplication.GetPaymentAuthority(oId);
        if (string.IsNullOrWhiteSpace(expectedAuthority) ||
            !string.Equals(expectedAuthority, authority, StringComparison.Ordinal))
        {
            _logger.LogWarning("Payment callback authority mismatch for order {OrderId}", oId);
            return RedirectToPage("/PaymentResult", failedResult);
        }

        if (!string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase))
            return RedirectToPage("/PaymentResult", failedResult);

        var amount = _orderApplication.GetAmountBy(oId);
        if (amount <= 0)
            return RedirectToPage("/PaymentResult", failedResult);

        try
        {
            var verification = _zarinPalFactory.CreateVerificationRequest(
                authority,
                amount.ToString(CultureInfo.InvariantCulture));

            if (verification.Status != 100 && verification.Status != 101)
                return RedirectToPage("/PaymentResult", failedResult);

            var issueTrackingNo = _orderApplication.PaymentSucceeded(oId, verification.RefID, authority);
            if (string.IsNullOrWhiteSpace(issueTrackingNo))
            {
                _logger.LogError(
                    "Payment was verified by the gateway but finalization failed for order {OrderId}",
                    oId);

                return RedirectToPage(
                    "/PaymentResult",
                    new PaymentResult().Failed(
                        "پرداخت تأیید شد، اما ثبت نهایی سفارش با مشکل مواجه شد. لطفاً پشتیبانی را مطلع کنید."));
            }

            Response.Cookies.Delete(CheckoutModel.CookieName);
            return RedirectToPage(
                "/PaymentResult",
                new PaymentResult().Succeeded("پرداخت با موفقیت انجام شد.", issueTrackingNo));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Payment verification failed for order {OrderId}", oId);
            return RedirectToPage(
                "/PaymentResult",
                new PaymentResult().Failed("ارتباط با درگاه پرداخت با مشکل مواجه شد. وضعیت سفارش را از پشتیبانی پیگیری کنید."));
        }
    }
}
