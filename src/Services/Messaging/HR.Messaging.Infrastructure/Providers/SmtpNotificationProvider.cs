using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using HR.Shared.Contracts.Events;

namespace HR.Messaging.Infrastructure.Providers;

public class SmtpNotificationProvider : INotificationProvider
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpNotificationProvider> _logger;

    public SmtpNotificationProvider(IConfiguration configuration, ILogger<SmtpNotificationProvider> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public ProviderType ProviderType => ProviderType.Smtp;
    public NotificationType NotificationType => NotificationType.Email;

    public async Task<bool> SendAsync(string to, string subject, string body, List<MessageAttachment>? attachments = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var email = new MimeMessage();
            var fromAddress = _configuration["Messaging:Smtp:User"] ?? throw new InvalidOperationException("SMTP User is not configured.");
            email.From.Add(MailboxAddress.Parse(fromAddress));
            email.To.Add(MailboxAddress.Parse(to));
            email.Subject = subject;
            var builder = new BodyBuilder { HtmlBody = body };

            if (attachments != null && attachments.Any())
            {
                foreach (var attachment in attachments)
                {
                    try
                    {
                        var httpClient = new HttpClient(); // Simple client for the mock/infra version
                        var fileBytes = await httpClient.GetByteArrayAsync(attachment.MediaUrl, cancellationToken);
                        builder.Attachments.Add(attachment.FileName, fileBytes, ContentType.Parse(attachment.ContentType ?? "application/octet-stream"));
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to attach file {FileName} in SmtpNotificationProvider.", attachment.FileName);
                    }
                }
            }

            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(
                _configuration["Messaging:Smtp:Host"],
                int.Parse(_configuration["Messaging:Smtp:Port"] ?? "587"),
                MailKit.Security.SecureSocketOptions.StartTls,
                cancellationToken);

            await smtp.AuthenticateAsync(
                _configuration["Messaging:Smtp:User"],
                _configuration["Messaging:Smtp:Password"],
                cancellationToken);

            await smtp.SendAsync(email, cancellationToken);
            await smtp.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email sent successfully to {To} via SMTP.", to);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To} via SMTP.", to);
            return false;
        }
    }
}
