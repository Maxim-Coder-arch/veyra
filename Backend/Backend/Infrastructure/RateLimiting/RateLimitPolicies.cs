namespace Backend.Infrastructure.RateLimiting;

public static class RateLimitPolicies
{
    /// <summary>Вход: защита от перебора пароля.</summary>
    public const string Login = "auth-login";

    /// <summary>Регистрация: защита от массового создания аккаунтов.</summary>
    public const string Register = "auth-register";

    /// <summary>Обновление токена и выход.</summary>
    public const string TokenRefresh = "auth-token";
}
