using Backend.Application.Interfaces;

namespace Backend.Tests;

public sealed class FakeEmailSender : IEmailSender
{
    private readonly object _sync = new();

    public List<EmailMessage> Sent { get; } = new();

    public bool ShouldSucceed { get; set; } = true;

    public Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (!ShouldSucceed)
        {
            return Task.FromResult(false);
        }

        lock (_sync)
        {
            Sent.Add(message);
        }

        return Task.FromResult(true);
    }
}
