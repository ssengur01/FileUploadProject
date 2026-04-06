using Microsoft.EntityFrameworkCore;
using HR.ReportWorker.Models;
using HR.FileUpload.Infrastructure.Persistence;
using HR.User.Infrastructure.Persistence;

namespace HR.ReportWorker.Services;

public class ReportingService : IReportingService
{
    private readonly FileUploadDbContext _fileContext;
    private readonly UserDbContext _userContext;

    public ReportingService(FileUploadDbContext fileContext, UserDbContext userContext)
    {
        _fileContext = fileContext;
        _userContext = userContext;
    }

    public async Task<DailyReportData> GetDailyReportAsync()
    {
        var yesterday = DateTime.UtcNow.AddDays(-1);

        // 1. Dosya İstatistikleri
        var files = await _fileContext.FileDocuments
            .Where(f => f.CreatedAt >= yesterday)
            .ToListAsync();

        var totalCount = files.Count;
        var totalSize = files.Sum(f => f.FileSizeBytes);

        // 2. Blockchain Onay Durumları
        var blockchainStatuses = files
            .GroupBy(f => f.BlockchainStatus)
            .Select(g => new BlockchainStatusCount
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToList();

        // 3. En Aktif Kullanıcılar (Son 24 saat içinde en çok dosya yükleyen 5 kişi)
        var topSellers = files
            .GroupBy(f => f.UserId)
            .OrderByDescending(g => g.Count())
            .Take(5)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToList();

        var activeUserStats = new List<ActiveUserStats>();

        foreach (var seller in topSellers)
        {
            var user = await _userContext.UserProfiles
                .FirstOrDefaultAsync(u => u.IdentityId == seller.UserId);

            if (user != null)
            {
                activeUserStats.Add(new ActiveUserStats
                {
                    UserId = user.IdentityId.ToString(),
                    UserName = user.FullName,
                    UserEmail = user.Email,
                    UploadCount = seller.Count
                });
            }
            else
            {
                activeUserStats.Add(new ActiveUserStats
                {
                    UserId = seller.UserId.ToString(),
                    UserName = "Bilinmeyen Kullanıcı",
                    UserEmail = "-",
                    UploadCount = seller.Count
                });
            }
        }

        return new DailyReportData
        {
            TotalFileCount = totalCount,
            TotalFileSize = totalSize,
            BlockchainStatuses = blockchainStatuses,
            TopActiveUsers = activeUserStats
        };
    }
}
