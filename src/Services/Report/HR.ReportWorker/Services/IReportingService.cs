using System.Threading.Tasks;
using HR.ReportWorker.Models;

namespace HR.ReportWorker.Services;

public interface IReportingService
{
    Task<DailyReportData> GetDailyReportAsync();
}
