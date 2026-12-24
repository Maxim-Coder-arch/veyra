namespace Backend.Application.Interfaces;

public interface IEmailSender
{
    /// <summary>
    /// Отправляет письмо. Возвращает false, если почтовая инфраструктура не настроена
    /// или отправка завершилась ошибкой — вызывающий код не должен считать операцию успешной.
    /// </summary>
    Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public class EmailMessage
{
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string TextBody { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;
}
