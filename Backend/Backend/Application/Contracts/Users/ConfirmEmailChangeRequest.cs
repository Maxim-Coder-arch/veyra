using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Contracts.Users;

public class ConfirmEmailChangeRequest
{
    [Required(ErrorMessage = "Введите токен подтверждения")]
    public string Token { get; set; } = string.Empty;
}
