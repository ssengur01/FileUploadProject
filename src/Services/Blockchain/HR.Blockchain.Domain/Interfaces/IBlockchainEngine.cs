namespace HR.Blockchain.Domain.Interfaces;

public interface IBlockchainEngine
{
    Task<string> RecordHashAsync(string uniqueId, string fileHash, DateTime timestamp, CancellationToken cancellationToken = default);
    Task<string?> QueryHashAsync(string uniqueId, CancellationToken cancellationToken = default);
}
