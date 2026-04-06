using System.Threading.Tasks;

namespace HR.ReportWorker.Services;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
}
