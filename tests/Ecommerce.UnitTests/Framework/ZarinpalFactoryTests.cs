using _0_Framework.Application.ZarinPal;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Ecommerce.UnitTests.Framework;

public class ZarinPalFactoryTests
{
    [Fact]
    public void Constructor_RejectsUnsupportedGatewayPrefix()
    {
        var configuration = CreateConfiguration(("Payment:method", "invalid"));

        Assert.Throws<InvalidOperationException>(() => new ZarinPalFactory(configuration));
    }

    [Fact]
    public void CreatePaymentRequest_RejectsNonPositiveOrderId()
    {
        var factory = new ZarinPalFactory(CreateConfiguration(
            ("Payment:method", "sandbox"),
            ("Payment:merchant", "valid-merchant"),
            ("Payment:siteUrl", "https://shop.example.com")));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            factory.CreatePaymentRequest("1000", "", "", "test", 0));
    }

    [Theory]
    [InlineData("http://shop.example.com")]
    [InlineData("not-a-url")]
    public void CreatePaymentRequest_RequiresAnAbsoluteHttpsCallbackBaseUrl(string siteUrl)
    {
        var factory = new ZarinPalFactory(CreateConfiguration(
            ("Payment:method", "sandbox"),
            ("Payment:merchant", "valid-merchant"),
            ("Payment:siteUrl", siteUrl)));

        Assert.Throws<InvalidOperationException>(() =>
            factory.CreatePaymentRequest("1000", "", "", "test", 1));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("not-a-number")]
    [InlineData("2147483648")]
    public void CreatePaymentRequest_RejectsInvalidAmountsBeforeCallingGateway(string amount)
    {
        var factory = new ZarinPalFactory(CreateConfiguration(
            ("Payment:method", "sandbox"),
            ("Payment:merchant", "valid-merchant"),
            ("Payment:siteUrl", "https://shop.example.com")));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            factory.CreatePaymentRequest(amount, "", "", "test", 1));
    }

    [Fact]
    public void CreatePaymentRequest_RequiresMerchantConfigurationBeforeNetworkCall()
    {
        var factory = new ZarinPalFactory(CreateConfiguration(
            ("Payment:method", "sandbox"),
            ("Payment:siteUrl", "https://shop.example.com")));

        var exception = Assert.Throws<InvalidOperationException>(() =>
            factory.CreatePaymentRequest("1000", "", "", "test", 1));

        Assert.Contains("Payment:merchant", exception.Message);
    }

    [Fact]
    public void CreateVerificationRequest_RejectsEmptyAuthorityBeforeNetworkCall()
    {
        var factory = new ZarinPalFactory(CreateConfiguration(
            ("Payment:method", "sandbox"),
            ("Payment:merchant", "valid-merchant")));

        Assert.Throws<ArgumentException>(() =>
        {
            factory.CreateVerificationRequest(" ", "1000");
        });
    }

    private static IConfiguration CreateConfiguration(params (string Key, string Value)[] values)
    {
        var dictionary = values.ToDictionary(item => item.Key, item => (string?)item.Value);
        return new ConfigurationBuilder().AddInMemoryCollection(dictionary).Build();
    }
}