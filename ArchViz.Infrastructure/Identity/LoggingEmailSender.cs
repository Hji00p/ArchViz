using ArchViz.Application.Auth;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArchViz.Infrastructure.Identity;

/// <summary>
/// Placeholder email sender: nothing is sent. In Development the whole email is written
/// to the log, so confirmation and reset links can be copied from the console.
/// In other environments only the recipient and subject are logged, because the body holds
/// one-time tokens that would let anyone who reads the logs take over the account.
/// Replace with an SMTP or SendGrid implementation of <see cref="IEmailSender"/> for production.
/// </summary>
public sealed class LoggingEmailSender(
    ILogger<LoggingEmailSender> logger,
    IHostEnvironment environment) : IEmailSender
{
    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        if (environment.IsDevelopment())
        {
            logger.LogWarning("Email (not sent, development sender) to {To}: {Subject}\n{Body}", to, subject, htmlBody);
        }
        else
        {
            logger.LogError("Email to {To} was not sent: no email sender is configured. Subject: {Subject}", to, subject);
        }

        return Task.CompletedTask;
    }
}
