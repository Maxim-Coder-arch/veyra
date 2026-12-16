using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Contracts.Auth;

public class LoginRequest
{
    [Required(ErrorMessage = "Введите электронную почту")]
    [EmailAddress(ErrorMessage = "Некорректная электронная почта")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите пароль")]
    public string Password { get; set; } = string.Empty;
}
