using System.Security.Claims;
using _0_Framework.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

namespace _0_Framework.Application;

public class AuthHelper : IAuthHelper
{
    private readonly IHttpContextAccessor _contextAccessor;

    public AuthHelper(IHttpContextAccessor contextAccessor)
    {
        _contextAccessor = contextAccessor;
    }

    private HttpContext HttpContext =>
        _contextAccessor.HttpContext ?? throw new InvalidOperationException("No active HTTP context.");

    public bool IsAuthenticated()
        => _contextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    public string CurrentAccountRole()
        => IsAuthenticated()
            ? HttpContext.User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty
            : string.Empty;

    public async Task SignInAsync(AuthViewModel account)
    {
        ArgumentNullException.ThrowIfNull(account);

        var claims = new List<Claim>
        {
            new("AccountId", account.Id.ToString()),
            new(ClaimTypes.Name, account.Fullname ?? string.Empty),
            new(ClaimTypes.Role, account.RoleId.ToString()),
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new("Username", account.Username ?? string.Empty),
            new("Permissions", JsonConvert.SerializeObject(account.Permissions ?? new List<int>())),
            new("ProfilePhoto", account.ProfilePhoto ?? string.Empty)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties
        {
            IsPersistent = false,
            AllowRefresh = true
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            properties);
    }

    public AuthViewModel CurrentAccountInfo()
    {
        var result = new AuthViewModel();
        if (!IsAuthenticated())
            return result;

        var claims = HttpContext.User;
        if (long.TryParse(claims.FindFirst("AccountId")?.Value, out var id))
            result.Id = id;
        if (long.TryParse(claims.FindFirst(ClaimTypes.Role)?.Value, out var roleId))
            result.RoleId = roleId;

        result.Username = claims.FindFirst("Username")?.Value ?? string.Empty;
        result.Fullname = claims.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
        result.Role = Roles.GetRoleBy(result.RoleId);
        result.ProfilePhoto = claims.FindFirst("ProfilePhoto")?.Value ?? string.Empty;
        return result;
    }

    public List<int> GetPermissions()
    {
        if (!IsAuthenticated())
            return new List<int>();

        var json = HttpContext.User.FindFirst("Permissions")?.Value;
        if (string.IsNullOrWhiteSpace(json))
            return new List<int>();

        try
        {
            return JsonConvert.DeserializeObject<List<int>>(json) ?? new List<int>();
        }
        catch (JsonException)
        {
            return new List<int>();
        }
    }

    public long CurrentAccountId()
    {
        return IsAuthenticated() &&
               long.TryParse(HttpContext.User.FindFirst("AccountId")?.Value, out var id)
            ? id
            : 0;
    }

    public async Task SignOutAsync()
    {
        if (_contextAccessor.HttpContext is not null)
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
