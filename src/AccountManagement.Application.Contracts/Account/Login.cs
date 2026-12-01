using System.ComponentModel.DataAnnotations;
using _0_Framework.Application;

namespace AccountManagement.Application.Contracts.Account;

public class Login
{
    [Required(ErrorMessage = ValidationMessage.IsRequired)]
    public string Username { get; set; }

    [Required(ErrorMessage = ValidationMessage.IsRequired)]
    public string Password { get; set; }
}