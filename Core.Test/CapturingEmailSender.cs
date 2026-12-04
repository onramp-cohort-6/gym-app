using Core.Application.Common.Email;
using Core.Application.Common.Interfaces;

namespace Core.Test;

/// <summary>
/// Test double that records the last email sent instead of delivering it, so tests can
/// recover a raw one-time token that production code only ever emails to the user
/// (the DB stores just the hash).
/// </summary>
internal sealed class CapturingEmailSender : IEmailSender
{
    public bool Active { get; init; } = true;

    /// <summary>When true every send throws, to simulate a failing provider (S9 health tests).</summary>
    public bool FailSends { get; set; }

    /// <summary>When true the plain and multipart <c>SendAsync</c> throw, to simulate a failing provider for notices built in code (MFA reset).</summary>
    public bool FailPlainSends { get; set; }
    public bool DeliversExternally => Active;
    public Task<bool> HasValidSettingsAsync(CancellationToken cancellationToken = default) => Task.FromResult(Active);

    public string? LastToEmail { get; private set; }
    public string? LastSubject { get; private set; }
    public string? LastBody { get; private set; }

    /// <summary>Every body sent through <c>SendAsync</c>, in order (the last one alone loses the notice when a security alert follows it).</summary>
    public List<string> Bodies { get; } = [];
    public TemplateEmail? LastTemplate { get; private set; }

    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        if (FailPlainSends) throw new InvalidOperationException("simulated provider failure");
        LastToEmail = toEmail;
        LastSubject = subject;
        LastBody = body;
        Bodies.Add(body);
        return Task.CompletedTask;
    }

    public Task SendTemplateAsync(string toEmail, TemplateEmail message, CancellationToken cancellationToken = default)
    {
        if (FailSends) throw new InvalidOperationException("simulated provider failure");
        LastToEmail = toEmail;
        LastSubject = message.Subject;
        LastTemplate = message;
        return Task.CompletedTask;
    }
}
