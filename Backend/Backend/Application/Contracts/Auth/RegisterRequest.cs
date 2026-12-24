using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Contracts.Auth;

public class RegisterRequest
{
    [Required(ErrorMessage = "Введите имя пользователя")]
    [StringLength(30, MinimumLength = 3,
        ErrorMessage = "Имя пользователя должно содержать от 3 до 30 символов")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите электронную почту")]
    [EmailAddress(ErrorMessage = "Некорректная электронная почта")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите пароль")]
    [StringLength(128, MinimumLength = 15,
        ErrorMessage = "Пароль должен содержать от 15 до 128 символов")]
    public string Password { get; set; } = string.Empty;

    [StringLength(50)]
    public string? DisplayName { get; set; }
}
