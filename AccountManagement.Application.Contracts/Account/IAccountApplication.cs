using _0_Framework.Application;

namespace AccountManagement.Application.Contracts.Account;

public interface IAccountApplication
{
    Task LogoutAsync();
    EditAccount GetDetails(long id);
    List<AccountViewModel> GetAccounts();
    Task<OperationResult> LoginAsync(Login command);
    OperationResult Edit(EditAccount command);
    OperationResult Register(RegisterAccount command);
    OperationResult RegisterPublic(RegisterAccount command);
    OperationResult ChangePassword(ChangePassword command);
    List<AccountViewModel> Search(AccountSearchModel searchModel);
}