namespace Backend.Application.Common;

public static class PasswordPolicy
{
    public const int MinLength = 15;
    public const int MaxLength = 128;

    public static string? Validate(string? password)
    {
        if (password == null || password.Length < MinLength || password.Length > MaxLength)
        {
            return $"Пароль должен содержать от {MinLength} до {MaxLength} символов";
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            return "Пароль должен содержать буквы и цифры";
        }

        return null;
    }
}
