using AspNetCoreIdentityApp.Service.Services;
using System.Collections.Concurrent;

namespace AspNetCoreIdentityApp.Tests.Infrastructure;

/// <summary>Captures outgoing e-mails instead of sending them.</summary>
public sealed class FakeEmailService : IEmailService
{
    public ConcurrentQueue<SentEmail> Sent { get; } = new();

    public Task SendResetPasswordEmail(string resetEmailLink, string toEmail)
    {
        Sent.Enqueue(new SentEmail(toEmail, resetEmailLink));
        return Task.CompletedTask;
    }

    public SentEmail? LastTo(string email) => Sent.LastOrDefault(x => x.To == email);
}

public sealed record SentEmail(string To, string Link);
