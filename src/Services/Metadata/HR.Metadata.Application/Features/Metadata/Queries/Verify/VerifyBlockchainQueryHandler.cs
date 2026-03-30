using System.Linq.Expressions;
using System.Net.Http;
using System.Net.Http.Json;
using HR.Metadata.Application.DTOs;
using Microsoft.Extensions.Configuration;
using HR.Metadata.Application.Interfaces;
using HR.Metadata.Domain.Entities;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.Verify;

public class VerifyBlockchainQueryHandler : IRequestHandler<VerifyBlockchainQuery, Result<VerifyResultDto>>
{
    private readonly IGenericRepository<PdfMetadata> _repository;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _blockchainBaseUrl;

    public VerifyBlockchainQueryHandler(
        IGenericRepository<PdfMetadata> repository, 
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _repository = repository;
        _httpClientFactory = httpClientFactory;
        _blockchainBaseUrl = configuration["Blockchain:ApiUrl"] ?? "http://blockchain-api:8080";
    }

    public async Task<Result<VerifyResultDto>> Handle(VerifyBlockchainQuery request, CancellationToken cancellationToken)
    {
        // DB'den metadata bul
        var records = await _repository.FindAsync(m => m.UniqueId == request.UniqueId, cancellationToken);
        var metadata = records.FirstOrDefault();

        if (metadata is null)
            return Result<VerifyResultDto>.Failure($"UniqueId '{request.UniqueId}' için metadata bulunamadı.");

        // Blockchain'den hash sorgula (Yeni Mikroservis üzerinden)
        string? blockchainHash = null;
        try
        {
            var client = _httpClientFactory.CreateClient();
            var response = await client.GetFromJsonAsync<BlockchainVerifyResponse>(
                $"{_blockchainBaseUrl}/api/blockchain/verify/{request.UniqueId}", cancellationToken);
            
            blockchainHash = response?.Hash;
        }
        catch (Exception ex)
        {
            // Log error
        }

        var isVerified = !string.IsNullOrEmpty(blockchainHash) &&
                         string.Equals(blockchainHash, metadata.FileHash, StringComparison.OrdinalIgnoreCase);

        return Result<VerifyResultDto>.Success(new VerifyResultDto
        {
            UniqueId = request.UniqueId,
            IsVerified = isVerified,
            BlockchainHash = blockchainHash,
            StoredHash = metadata.FileHash,
            TxId = metadata.BlockchainTxId,
            ConfirmedAt = metadata.BlockchainConfirmedAt,
            Message = isVerified
                ? "✅ Dosya bütünlüğü doğrulandı. Blockchain hash eşleşiyor."
                : "❌ Hash eşleşmiyor veya blockchain kaydı bulunamadı."
        });
    }
    private class BlockchainVerifyResponse
    {
        public string UniqueId { get; set; } = default!;
        public string Hash { get; set; } = default!;
        public bool Verified { get; set; }
    }
}
