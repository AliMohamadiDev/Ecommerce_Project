using System.Globalization;
using Microsoft.Extensions.Configuration;
using RestSharp;
using RestSharp.Serialization.Json;

namespace _0_Framework.Application.ZarinPal;

public class ZarinPalFactory : IZarinPalFactory
{
    private readonly IConfiguration _configuration;
    private readonly string _merchantId;

    public string Prefix { get; set; }

    public ZarinPalFactory(IConfiguration configuration)
    {
        _configuration = configuration;
        Prefix = (_configuration["Payment:method"] ?? "sandbox").Trim().ToLowerInvariant();
        _merchantId = _configuration["Payment:merchant"] ?? string.Empty;

        if (Prefix is not ("www" or "sandbox"))
            throw new InvalidOperationException("Payment:method must be either 'www' or 'sandbox'.");
    }

    public PaymentResponse CreatePaymentRequest(
        string amount,
        string mobile,
        string email,
        string description,
        long orderId)
    {
        if (orderId <= 0)
            throw new ArgumentOutOfRangeException(nameof(orderId));

        var callbackBaseUrl = _configuration["Payment:siteUrl"];
        if (!Uri.TryCreate(callbackBaseUrl, UriKind.Absolute, out var siteUri) ||
            siteUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Payment:siteUrl must be an absolute HTTPS URL.");

        var requestBody = new PaymentRequest
        {
            Mobile = mobile ?? string.Empty,
            Email = email ?? string.Empty,
            CallbackURL = $"{siteUri.ToString().TrimEnd('/')}/PaymentCallback?oId={orderId}",
            Description = string.IsNullOrWhiteSpace(description) ? "خرید از فروشگاه" : description,
            Amount = ParseAmount(amount),
            MerchantID = RequireMerchantId()
        };

        var client = CreateClient($"https://{Prefix}.zarinpal.com/pg/rest/WebGate/PaymentRequest.json");
        var request = new RestRequest(Method.POST);
        request.AddHeader("Accept", "application/json");
        request.AddHeader("Content-Type", "application/json");
        request.AddJsonBody(requestBody);

        var response = client.Execute<PaymentResponse>(request);
        if (response is null || !response.IsSuccessful || response.Data is null)
            throw new InvalidOperationException(
                $"The payment gateway request failed. HTTP status: {(int?)response?.StatusCode ?? 0}.");

        if (response.Data.Status != 100 || string.IsNullOrWhiteSpace(response.Data.Authority))
            throw new InvalidOperationException(
                $"The payment gateway rejected the request. Gateway status: {response.Data.Status}.");

        return response.Data;
    }

    public VerificationResponse CreateVerificationRequest(string authority, string amount)
    {
        if (string.IsNullOrWhiteSpace(authority))
            throw new ArgumentException("Payment authority is required.", nameof(authority));

        var requestBody = new VerificationRequest
        {
            Amount = ParseAmount(amount),
            MerchantID = RequireMerchantId(),
            Authority = authority
        };

        var client = CreateClient($"https://{Prefix}.zarinpal.com/pg/rest/WebGate/PaymentVerification.json");
        var request = new RestRequest(Method.POST);
        request.AddHeader("Accept", "application/json");
        request.AddHeader("Content-Type", "application/json");
        request.AddJsonBody(requestBody);

        var response = client.Execute<VerificationResponse>(request);
        if (response is null || !response.IsSuccessful || response.Data is null)
            throw new InvalidOperationException(
                $"The payment verification request failed. HTTP status: {(int?)response?.StatusCode ?? 0}.");

        return response.Data;
    }

    private static RestClient CreateClient(string url)
    {
        var client = new RestClient(url)
        {
            Timeout = 15000
        };
        return client;
    }

    private string RequireMerchantId()
    {
        if (string.IsNullOrWhiteSpace(_merchantId) ||
            _merchantId.Equals("YOUR-ZARINPAL-MERCHANT-ID", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Configure a valid Payment:merchant value outside source control.");

        return _merchantId;
    }

    private static int ParseAmount(string amount)
    {
        if (!decimal.TryParse(amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ||
            value <= 0 ||
            value > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be a positive integer.");

        return decimal.ToInt32(decimal.Round(value, 0, MidpointRounding.AwayFromZero));
    }
}
