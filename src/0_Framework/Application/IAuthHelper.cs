namespace _0_Framework.Application;

public interface IAuthHelper
{
    Task SignOutAsync();
    bool IsAuthenticated();
    string CurrentAccountRole();
    Task SignInAsync(AuthViewModel account);
    AuthViewModel CurrentAccountInfo();
    List<int> GetPermissions();
    long CurrentAccountId();
}