using HR.Blockchain.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HR.Blockchain.Infrastructure.Services;

public class BlockchainEngine : IBlockchainEngine
{
    private readonly ILogger<BlockchainEngine> _logger;
    private readonly bool _simulationMode;
    private readonly string? _fabricGatewayUrl;

    
    private static readonly Dictionary<string, string> SimulatedLedger = new();

    public BlockchainEngine(IConfiguration configuration, ILogger<BlockchainEngine> logger)
    {
        _logger = logger;
        _simulationMode = configuration.GetValue<bool>("Blockchain:SimulationMode", true);
        _fabricGatewayUrl = configuration["Blockchain:FabricGatewayUrl"];
    }

    public async Task<string> RecordHashAsync(string uniqueId, string fileHash, DateTime timestamp, CancellationToken cancellationToken = default)
    {
        if (_simulationMode)
        {
            var txId = $"SIM-{Guid.NewGuid():N}";
            SimulatedLedger[uniqueId] = fileHash;

            _logger.LogInformation(
                "[SIM] Blockchain Microservice: Hash kaydedildi. UniqueId: {UniqueId}, TxId: {TxId}",
                uniqueId, txId);

            await Task.Delay(200, cancellationToken);
            return txId;
        }

        throw new NotImplementedException("Gerçek Fabric entegrasyonu henüz yapılandırılmadı.");
    }

    public async Task<string?> QueryHashAsync(string uniqueId, CancellationToken cancellationToken = default)
    {
        if (_simulationMode)
        {
            SimulatedLedger.TryGetValue(uniqueId, out var hash);
            await Task.Delay(100, cancellationToken);
            return hash;
        }

        throw new NotImplementedException("Gerçek Fabric entegrasyonu henüz yapılandırılmadı.");
    }
}
