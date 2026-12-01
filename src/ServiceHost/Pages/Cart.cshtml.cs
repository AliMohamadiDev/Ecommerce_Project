using System.Text.Json;
using _01_LampshadeQuery.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ShopManagement.Application.Contracts.Order;

namespace ServiceHost.Pages;

public class CartModel : PageModel
{
    public const string CookieName = "cart-items";
    private static readonly JsonSerializerOptions CartJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        MaxDepth = 8
    };

    public List<CartItem> CartItems { get; private set; } = new();

    private readonly ICartCalculatorService _cartCalculatorService;

    public CartModel(ICartCalculatorService cartCalculatorService)
    {
        _cartCalculatorService = cartCalculatorService;
    }

    public IActionResult OnGet()
    {
        if (!TryReadCart(out var requestedItems))
            return Page();

        try
        {
            CartItems = _cartCalculatorService.ComputeCart(requestedItems).Items;
        }
        catch (ArgumentException)
        {
            CartItems = new List<CartItem>();
            Response.Cookies.Delete(CookieName);
        }

        return Page();
    }

    public IActionResult OnPostRemoveFromCart(long id)
    {
        if (TryReadCart(out var requestedItems))
        {
            requestedItems.RemoveAll(x => x.Id == id);
            WriteCartCookie(requestedItems);
        }

        return RedirectToPage("/Cart");
    }

    public IActionResult OnPostGoToCheckOut()
    {
        if (!TryReadCart(out var requestedItems) || requestedItems.Count == 0)
            return RedirectToPage("/Cart");

        try
        {
            var cart = _cartCalculatorService.ComputeCart(requestedItems);
            if (cart.Items.Count == 0 || cart.Items.Any(x => !x.IsInStock))
                return RedirectToPage("/Cart");
        }
        catch (ArgumentException)
        {
            Response.Cookies.Delete(CookieName);
            return RedirectToPage("/Cart");
        }

        return RedirectToPage("/Checkout");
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

    private void WriteCartCookie(List<CartItem> items)
    {
        if (items.Count == 0)
        {
            Response.Cookies.Delete(CookieName);
            return;
        }

        Response.Cookies.Append(
            CookieName,
            JsonSerializer.Serialize(items.Select(x => new { id = x.Id, count = x.Count })),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddDays(2),
                HttpOnly = false, // The storefront JavaScript maintains the lightweight cart identifiers.
                Secure = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true
            });
    }
}
