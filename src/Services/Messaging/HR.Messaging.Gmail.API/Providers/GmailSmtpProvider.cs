using HR.Messaging.Domain.Enums;
using HR.Messaging.Domain.Interfaces;
using HR.Messaging.Gmail.API.Services;
using HR.Shared.Contracts.Events;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace HR.Messaging.Gmail.API.Providers;


public class GmailSmtpProvider : INotificationProvider
{
    private readonly IConfiguration _configuration;
    private readonly IMinioDownloadService _minioDownload;
    private readonly ILogger<GmailSmtpProvider> _logger;

    public GmailSmtpProvider(
        IConfiguration configuration, 
        IMinioDownloadService minioDownload,
        ILogger<GmailSmtpProvider> logger)
    {
        _configuration = configuration;
        _minioDownload = minioDownload;
        _logger = logger;
    }

    public ProviderType ProviderType => ProviderType.Smtp;
    public NotificationType NotificationType => NotificationType.Email;

    public async Task<bool> SendAsync(string to, string subject, string body, List<MessageAttachment>? attachments = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var fromAddress = _configuration["Gmail:User"]
                ?? throw new InvalidOperationException("Gmail:User is not configured.");
            var password = _configuration["Gmail:Password"]
                ?? throw new InvalidOperationException("Gmail:Password is not configured.");
            var host = _configuration["Gmail:Host"] ?? "smtp.gmail.com";
            var port = int.Parse(_configuration["Gmail:Port"] ?? "587");
            var displayName = _configuration["Gmail:DisplayName"] ?? "HR System";

            var email = new MimeMessage();
            email.From.Add(new MailboxAddress(displayName, fromAddress));
            email.To.Add(MailboxAddress.Parse(to));
            email.Subject = subject;

            var builder = new BodyBuilder
            {
                HtmlBody = body
            };

            if (attachments != null && attachments.Any())
            {
                foreach (var attachment in attachments)
                {
                    _logger.LogInformation("Gmail: Dosya eki indiriliyor ve ekleniyor: {FileName}, URL: {Url}", attachment.FileName, attachment.MediaUrl);
                    
                    try
                    {
                        var fileBytes = await _minioDownload.DownloadAsBytesAsync(attachment.MediaUrl, cancellationToken);
                        builder.Attachments.Add(attachment.FileName, fileBytes, ContentType.Parse(attachment.ContentType ?? "application/octet-stream"));
                        _logger.LogInformation("Gmail: Dosya başarıyla eklendi: {FileName}", attachment.FileName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Gmail: Dosya eki indirilemedi veya eklenemedi: {FileName}", attachment.FileName);
                        // Hata durumunda maili iptal etmiyoruz, sadece eki atlayabiliriz veya loglayabiliriz.
                    }
                }
            }

            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.StartTls, cancellationToken);
            await smtp.AuthenticateAsync(fromAddress, password, cancellationToken);
            await smtp.SendAsync(email, cancellationToken);
            await smtp.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Gmail: E-posta (ekleri dahil) başarıyla gönderildi → {To}", to);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gmail: E-posta gönderilemedi → {To}", to);
            return false;
        }
    }
}
