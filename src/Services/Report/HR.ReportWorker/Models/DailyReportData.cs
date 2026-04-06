using System.Collections.Generic;

namespace HR.ReportWorker.Models;

public class DailyReportData
{
    public int TotalFileCount { get; set; }
    public long TotalFileSize { get; set; }
    public List<BlockchainStatusCount> BlockchainStatuses { get; set; } = new();
    public List<ActiveUserStats> TopActiveUsers { get; set; } = new();
}

public class BlockchainStatusCount
{
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class ActiveUserStats
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public int UploadCount { get; set; }
}
