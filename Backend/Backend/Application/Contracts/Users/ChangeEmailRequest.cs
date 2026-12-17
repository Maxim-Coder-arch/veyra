using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Contracts.Users;

public class ChangeEmailRequest
{
    [Required(ErrorMessage = "Введите новый email")]
    [EmailAddress(ErrorMessage = "Некорректный email")]
    public string NewEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Введите текущий пароль")]
    public string CurrentPassword { get; set; } = string.Empty;
}
