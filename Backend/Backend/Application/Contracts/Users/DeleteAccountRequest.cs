using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Contracts.Users;

public class DeleteAccountRequest
{
    [Required(ErrorMessage = "Введите пароль")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Подтвердите удаление аккаунта")]
    public string Confirmation { get; set; } = string.Empty;
}
