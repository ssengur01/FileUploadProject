using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using HR.ReportWorker.Models;
using HR.ReportWorker.Services;

namespace HR.ReportWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly IHostApplicationLifetime _hostLifetime;

    public Worker(
        ILogger<Worker> logger, 
        IServiceProvider serviceProvider, 
        IConfiguration configuration,
        IHostApplicationLifetime hostLifetime)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _hostLifetime = hostLifetime;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ReportWorker rapor oluşturma işlemini başlattı: {time}", DateTimeOffset.Now);

        try
        {
            await GenerateAndSendReport();
            _logger.LogInformation("Günlük rapor işlemi başarıyla tamamlandı.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Rapor işlemi sırasında kritik bir hata oluştu.");
        }
        finally
        {
            // İşlem bittiğinde uygulamayı durdur (CronJob için uygun)
            _hostLifetime.StopApplication();
        }
    }

    private async Task GenerateAndSendReport()
    {
        using (var scope = _serviceProvider.CreateScope())
        {
            var reportingService = scope.ServiceProvider.GetRequiredService<IReportingService>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
            var toEmail = _configuration["EmailSettings:ToEmail"];

            var reportData = await reportingService.GetDailyReportAsync();
            var emailBody = BuildEmailBody(reportData);

            await emailService.SendEmailAsync(toEmail!, "Günlük İK Raporu - " + DateTime.Now.ToShortDateString(), emailBody);
        }
    }

    private string BuildEmailBody(DailyReportData data)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<h2>Günlük HR Dosya Yükleme Raporu</h2>");
        sb.AppendLine($"<p><strong>Tarih:</strong> {DateTime.Now:dd.MM.yyyy HH:mm}</p>");
        
        sb.AppendLine("<h3>Genel İstatistikler</h3>");
        sb.AppendLine("<ul>");
        sb.AppendLine($"    <li><strong>Toplam Yüklenen Dosya:</strong> {data.TotalFileCount}</li>");
        sb.AppendLine($"    <li><strong>Toplam Boyut:</strong> {data.TotalFileSize / (1024.0 * 1024.0):F2} MB</li>");
        sb.AppendLine("</ul>");

        sb.AppendLine("<h3>Blockchain Onay Durumları</h3>");
        sb.AppendLine("<table border='1' cellpadding='5' style='border-collapse: collapse;'>");
        sb.AppendLine("    <tr style='background-color: #f2f2f2;'><th>Durum</th><th>Adet</th></tr>");
        if (data.BlockchainStatuses != null)
        {
            foreach (var status in data.BlockchainStatuses)
            {
                sb.AppendLine($"    <tr><td>{status.Status}</td><td>{status.Count}</td></tr>");
            }
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<h3>En Aktif 5 Kullanıcı</h3>");
        sb.AppendLine("<table border='1' cellpadding='5' style='border-collapse: collapse;'>");
        sb.AppendLine("    <tr style='background-color: #f2f2f2;'><th>Kullanıcı</th><th>E-posta</th><th>Yükleme Sayısı</th></tr>");
        if (data.TopActiveUsers != null)
        {
            foreach (var user in data.TopActiveUsers)
            {
                sb.AppendLine($"    <tr><td>{user.UserName}</td><td>{user.UserEmail}</td><td>{user.UploadCount}</td></tr>");
            }
        }
        sb.AppendLine("</table>");

        sb.AppendLine("<br/><p>Bu rapor otomatik olarak oluşturulmuştur.</p>");

        return sb.ToString();
    }
}
