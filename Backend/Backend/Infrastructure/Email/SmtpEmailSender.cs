using System.Net;
using System.Net.Mail;
using Backend.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Email;

public class SmtpEmailSender : IEmailSender
{
    private readonly SmtpSettings _settings;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<SmtpSettings> options, ILogger<SmtpEmailSender> logger)
    {
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (!_settings.IsConfigured)
        {
            _logger.LogWarning(
                "SMTP is not configured (Email:Smtp:Host / Email:Smtp:From). Email to {Recipient} was not sent.",
                message.To);
            return false;
        }

        try
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(_settings.From),
                Subject = message.Subject,
                Body = message.TextBody,
                IsBodyHtml = false
            };
            mail.To.Add(message.To);

            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            if (!string.IsNullOrWhiteSpace(_settings.UserName))
            {
                client.Credentials = new NetworkCredential(_settings.UserName, _settings.Password);
            }

            await client.SendMailAsync(mail, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            if (ex is OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            // Логируем только тип ошибки и получателя: текст письма содержит токен,
            // а параметры SMTP-подключения — учётные данные, и в лог они попадать не должны.
            _logger.LogError(
                "Failed to send email to {Recipient}. Error type: {ErrorType}.",
                message.To,
                ex.GetType().Name);
            return false;
        }
    }
}
