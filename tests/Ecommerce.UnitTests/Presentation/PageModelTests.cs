using System.Text.Json;
using _0_Framework.Application;
using _0_Framework.Application.ZarinPal;
using _01_LampshadeQuery.Contracts;
using AccountManagement.Application.Contracts.Account;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ServiceHost.Pages;
using ShopManagement.Application.Contracts.Order;
using Xunit;

namespace Ecommerce.UnitTests.Presentation;

public class PageModelTests
{
    [Fact]
    public async Task AccountPage_LoginSuccessRedirectsToHome()
    {
        var application = new Mock<IAccountApplication>();
        application.Setup(x => x.LoginAsync(It.IsAny<Login>()))
            .ReturnsAsync(new OperationResult().Succeeded("Welcome"));
        var model = CreateAccountModel(application.Object);

        var result = await model.OnPostLogin(new Login
        {
            Username = "user",
            Password = "password"
        });

        Assert.Equal("/Index", Assert.IsType<RedirectToPageResult>(result).PageName);
        Assert.Equal("Welcome", model.LoginMessage);
    }

    [Fact]
    public async Task AccountPage_InvalidLoginDoesNotCallApplication()
    {
        var application = new Mock<IAccountApplication>();
        var model = CreateAccountModel(application.Object);
        model.ModelState.AddModelError("Username", "Required");

        var result = await model.OnPostLogin(new Login());

        Assert.Equal("/Account", Assert.IsType<RedirectToPageResult>(result).PageName);
        Assert.Equal("نام کاربری و رمز عبور را وارد کنید.", model.LoginMessage);
        application.Verify(x => x.LoginAsync(It.IsAny<Login>()), Times.Never);
    }

    [Fact]
    public async Task AccountPage_LogoutCallsApplicationAndRedirectsHome()
    {
        var application = new Mock<IAccountApplication>();
        var model = CreateAccountModel(application.Object);

        var result = await model.OnPostLogout();

        Assert.Equal("/Index", Assert.IsType<RedirectToPageResult>(result).PageName);
        application.Verify(x => x.LogoutAsync(), Times.Once);
    }

    [Fact]
    public void AccountPage_PublicRegistrationDelegatesToPublicRegistrationFlow()
    {
        var application = new Mock<IAccountApplication>();
        application.Setup(x => x.RegisterPublic(It.IsAny<RegisterAccount>()))
            .Returns(new OperationResult().Succeeded("Registered"));
        var model = CreateAccountModel(application.Object);
        var command = new RegisterAccount
        {
            Fullname = "Customer",
            Username = "customer",
            Password = "password",
            RePassword = "password",
            Mobile = "09120000000",
            RoleId = 1
        };

        var result = model.OnPostRegister(command);

        Assert.Equal("/Account", Assert.IsType<RedirectToPageResult>(result).PageName);
        Assert.Equal("Registered", model.RegisterMessage);
        application.Verify(x => x.RegisterPublic(It.Is<RegisterAccount>(x => x.RoleId == 1)), Times.Once);
    }

    [Fact]
    public void CartPage_OnGetRehydratesCartFromCookieThroughCalculator()
    {
        var calculator = new Mock<ICartCalculatorService>();
        var authoritativeCart = CreateCart(1, inStock: true);
        calculator.Setup(x => x.ComputeCart(It.IsAny<List<CartItem>>())).Returns(authoritativeCart);
        var model = new CartModel(calculator.Object);
        SetHttpContext(model, CreateCartCookie((1, 2)));

        var result = model.OnGet();

        Assert.IsType<PageResult>(result);
        Assert.Same(authoritativeCart.Items, model.CartItems);
        calculator.Verify(x => x.ComputeCart(It.Is<List<CartItem>>(items =>
            items.Count == 1 && items[0].Id == 1 && items[0].Count == 2)), Times.Once);
    }

    [Fact]
    public void CartPage_InvalidJsonCookieIsDeletedAndNeverReachesCalculator()
    {
        var calculator = new Mock<ICartCalculatorService>();
        var model = new CartModel(calculator.Object);
        SetHttpContext(model, "%7Bnot-json");

        var result = model.OnGet();

        Assert.IsType<PageResult>(result);
        Assert.Empty(model.CartItems);
        calculator.Verify(x => x.ComputeCart(It.IsAny<List<CartItem>>()), Times.Never);
        Assert.Contains("cart-items=;", model.PageContext.HttpContext.Response.Headers["Set-Cookie"].ToString());
    }

    [Fact]
    public void CartPage_RemoveFromCartWritesOnlyRemainingIdentifiersAndCounts()
    {
        var calculator = new Mock<ICartCalculatorService>();
        var model = new CartModel(calculator.Object);
        SetHttpContext(model, CreateCartCookie((1, 2), (2, 3)));

        var result = model.OnPostRemoveFromCart(1);

        Assert.Equal("/Cart", Assert.IsType<RedirectToPageResult>(result).PageName);
        var setCookie = model.PageContext.HttpContext.Response.Headers["Set-Cookie"].ToString();
        Assert.Contains("cart-items=", setCookie);
        Assert.Contains("%22id%22%3A2", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("%22count%22%3A3", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("UnitPrice", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Picture", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CartPage_CheckoutRedirectsOnlyWhenAllRecalculatedItemsAreInStock()
    {
        var calculator = new Mock<ICartCalculatorService>();
        calculator.SetupSequence(x => x.ComputeCart(It.IsAny<List<CartItem>>()))
            .Returns(CreateCart(1, inStock: true))
            .Returns(CreateCart(1, inStock: false));
        var model = new CartModel(calculator.Object);
        SetHttpContext(model, CreateCartCookie((1, 1)));

        var available = model.OnPostGoToCheckOut();
        var unavailable = model.OnPostGoToCheckOut();

        Assert.Equal("/Checkout", Assert.IsType<RedirectToPageResult>(available).PageName);
        Assert.Equal("/Cart", Assert.IsType<RedirectToPageResult>(unavailable).PageName);
    }

    [Fact]
    public void CheckoutPage_RejectsInvalidPaymentMethodBeforeCreatingOrder()
    {
        var calculator = new Mock<ICartCalculatorService>();
        calculator.Setup(x => x.ComputeCart(It.IsAny<List<CartItem>>())).Returns(CreateCart(1, true));
        var orders = new Mock<IOrderApplication>();
        var model = CreateCheckoutModel(calculator.Object, orders.Object, Mock.Of<IZarinPalFactory>());
        SetHttpContext(model, CreateCartCookie((1, 1)));

        var result = model.OnPostPay(99);

        Assert.IsType<BadRequestObjectResult>(result);
        orders.Verify(x => x.PlaceOrder(It.IsAny<Cart>()), Times.Never);
    }

    [Fact]
    public void CheckoutPage_CashPaymentCreatesOrderAndClearsCartCookie()
    {
        var calculator = new Mock<ICartCalculatorService>();
        calculator.Setup(x => x.ComputeCart(It.IsAny<List<CartItem>>())).Returns(CreateCart(1, true));
        var orders = new Mock<IOrderApplication>();
        orders.Setup(x => x.PlaceOrder(It.IsAny<Cart>())).Returns(123);
        var model = CreateCheckoutModel(calculator.Object, orders.Object, Mock.Of<IZarinPalFactory>());
        SetHttpContext(model, CreateCartCookie((1, 1)));

        var result = model.OnPostPay(2);

        Assert.Equal("/PaymentResult", Assert.IsType<RedirectToPageResult>(result).PageName);
        orders.Verify(x => x.PlaceOrder(It.Is<Cart>(cart => cart.PaymentMethod == 2)), Times.Once);
        Assert.Contains("cart-items=;", model.PageContext.HttpContext.Response.Headers["Set-Cookie"].ToString());
    }

    [Fact]
    public void CheckoutPage_OnlinePaymentStoresGatewayAuthorityAndRedirectsToGateway()
    {
        var calculator = new Mock<ICartCalculatorService>();
        calculator.Setup(x => x.ComputeCart(It.IsAny<List<CartItem>>())).Returns(CreateCart(1, true));
        var orders = new Mock<IOrderApplication>();
        orders.Setup(x => x.PlaceOrder(It.IsAny<Cart>())).Returns(456);
        var gateway = new Mock<IZarinPalFactory>();
        gateway.SetupGet(x => x.Prefix).Returns("sandbox");
        gateway.Setup(x => x.CreatePaymentRequest(It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), 456))
            .Returns(new PaymentResponse { Authority = "AUTH-456" });
        var model = CreateCheckoutModel(calculator.Object, orders.Object, gateway.Object);
        SetHttpContext(model, CreateCartCookie((1, 1)));

        var result = model.OnPostPay(1);

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("https://sandbox.zarinpal.com/pg/StartPay/AUTH-456", redirect.Url);
        orders.Verify(x => x.SetPaymentAuthority(456, "AUTH-456"), Times.Once);
    }

    [Fact]
    public void PaymentCallback_RejectsMismatchedAuthorityWithoutGatewayVerification()
    {
        var orders = new Mock<IOrderApplication>();
        orders.Setup(x => x.GetPaymentAuthority(12)).Returns("expected");
        var gateway = new Mock<IZarinPalFactory>();
        var model = CreatePaymentCallbackModel(gateway.Object, orders.Object);
        SetHttpContext(model);

        var result = model.OnGet(12, "attacker-value", "OK");

        Assert.Equal("/PaymentResult", Assert.IsType<RedirectToPageResult>(result).PageName);
        gateway.Verify(x => x.CreateVerificationRequest(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        orders.Verify(x => x.PaymentSucceeded(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void PaymentCallback_VerifiesGatewayAndFinalizesOrderForStatus100Or101()
    {
        foreach (var status in new[] { 100, 101 })
        {
            var orders = new Mock<IOrderApplication>();
            orders.Setup(x => x.GetPaymentAuthority(12)).Returns("authority-12");
            orders.Setup(x => x.GetAmountBy(12)).Returns(1500);
            orders.Setup(x => x.PaymentSucceeded(12, 777, "authority-12")).Returns("TRACK-12");
            var gateway = new Mock<IZarinPalFactory>();
            gateway.Setup(x => x.CreateVerificationRequest("authority-12", "1500"))
                .Returns(new VerificationResponse { Status = status, RefID = 777 });
            var model = CreatePaymentCallbackModel(gateway.Object, orders.Object);
            SetHttpContext(model, CreateCartCookie((1, 1)));

            var result = model.OnGet(12, "authority-12", "OK");

            Assert.Equal("/PaymentResult", Assert.IsType<RedirectToPageResult>(result).PageName);
            orders.Verify(x => x.PaymentSucceeded(12, 777, "authority-12"), Times.Once);
            Assert.Contains("cart-items=;", model.PageContext.HttpContext.Response.Headers["Set-Cookie"].ToString());
        }
    }

    [Fact]
    public void PaymentCallback_RejectsNonOkStatusBeforeCallingGateway()
    {
        var orders = new Mock<IOrderApplication>();
        orders.Setup(x => x.GetPaymentAuthority(12)).Returns("authority-12");
        var gateway = new Mock<IZarinPalFactory>();
        var model = CreatePaymentCallbackModel(gateway.Object, orders.Object);
        SetHttpContext(model);

        var result = model.OnGet(12, "authority-12", "NOK");

        Assert.IsType<RedirectToPageResult>(result);
        gateway.Verify(x => x.CreateVerificationRequest(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    private static AccountModel CreateAccountModel(IAccountApplication application)
    {
        var model = new AccountModel(application);
        SetHttpContext(model);
        return model;
    }

    private static CheckoutModel CreateCheckoutModel(
        ICartCalculatorService calculator,
        IOrderApplication orders,
        IZarinPalFactory gateway) =>
        new(calculator, orders, gateway, NullLogger<CheckoutModel>.Instance);

    private static PaymentCallbackModel CreatePaymentCallbackModel(
        IZarinPalFactory gateway,
        IOrderApplication orders) =>
        new(gateway, orders, NullLogger<PaymentCallbackModel>.Instance);

    private static Cart CreateCart(long productId, bool inStock)
    {
        var cart = new Cart { PayAmount = 1500, TotalAmount = 1500 };
        cart.Items.Add(new CartItem
        {
            Id = productId,
            Count = 1,
            UnitPrice = 1500,
            TotalItemPrice = 1500,
            ItemPayAmount = 1500,
            IsInStock = inStock
        });
        return cart;
    }

    private static string CreateCartCookie(params (long Id, int Count)[] items) =>
        Uri.EscapeDataString(JsonSerializer.Serialize(items.Select(x => new
        {
            id = x.Id,
            count = x.Count
        })));

    private static void SetHttpContext(PageModel model, string? cookieValue = null)
    {
        var context = new DefaultHttpContext();
        if (cookieValue is not null)
            context.Request.Headers.Cookie = $"{CartModel.CookieName}={cookieValue}";

        model.PageContext = new PageContext
        {
            HttpContext = context
        };
    }
}