using AccountManagement.Application.Contracts.Account;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ServiceHost.Pages
{
    public class AccountModel : PageModel
    {
        [TempData] public string LoginMessage { get; set; }
        [TempData] public string RegisterMessage { get; set; }

        private readonly IAccountApplication _accountApplication;

        public AccountModel(IAccountApplication accountApplication)
        {
            _accountApplication = accountApplication;
        }

        public void OnGet()
        {
            
        }

        public async Task<IActionResult> OnPostLogin(Login command)
        {
            if (!ModelState.IsValid)
            {
                LoginMessage = "نام کاربری و رمز عبور را وارد کنید.";
                return RedirectToPage("/Account");
            }

            var result = await _accountApplication.LoginAsync(command);

            if (result.IsSucceeded)
            {
                LoginMessage = result.Message;
                return RedirectToPage("/Index");
            }

            LoginMessage = result.Message;
            return RedirectToPage("/Account");
        }

        public async Task<IActionResult> OnPostLogout()
        {
            await _accountApplication.LogoutAsync();
            return RedirectToPage("/Index");
        }

        public IActionResult OnPostRegister(RegisterAccount command)
        {
            if (!ModelState.IsValid)
            {
                RegisterMessage = "اطلاعات واردشده معتبر نیست یا رمز عبور و تکرار آن مطابقت ندارند.";
                return RedirectToPage("/Account");
            }

            var result = _accountApplication.RegisterPublic(command);

            if (result.IsSucceeded)
            {
                RegisterMessage = result.Message;
                return RedirectToPage("/Account");
            }

            RegisterMessage = result.Message;
            return RedirectToPage("/Account");
        }
    }
}
