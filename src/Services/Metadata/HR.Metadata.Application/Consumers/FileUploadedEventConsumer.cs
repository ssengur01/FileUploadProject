using System.Security.Cryptography;
using HR.Metadata.Application.DTOs;
using HR.Metadata.Application.Interfaces;
using HR.Metadata.Domain.Entities;
using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;
using HR.Shared.Messaging.Abstractions;
using MassTransit;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace HR.Metadata.Application.Consumers;

/// <summary>
/// FileUploadedEvent consume edince şu 7 adımı çalıştırır:
/// 1. MinIO'dan PDF indir
/// 2. SHA-256 hash hesapla
/// 3. IPdfExtractorService ile metadata çıkar (sayfa, yazar, başlık…)
/// 4. PostgreSQL'e PdfMetadata kaydı oluştur   (status: pending)
/// 5. ElasticSearch'e index'le
/// 6. Blockchain'e hash + uniqueId kaydet       (status: confirmed)
/// 7. BlockchainConfirmedEvent publish et       (NotificationHub dinler)
/// </summary>
public class FileUploadedEventConsumer : IConsumer<FileUploadedEvent>
{
    private readonly IGenericRepository<PdfMetadata> _metadataRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMinioDownloadService _minioDownload;
    private readonly IElasticSearchService _elasticSearch;
    private readonly IPdfExtractorService _pdfExtractor;
    private readonly ITaggingService _taggingService;
    private readonly IUserGrpcClient _userGrpcClient;
    private readonly IEventBus _eventBus;
    private readonly ILogger<FileUploadedEventConsumer> _logger;

    public FileUploadedEventConsumer(
        IGenericRepository<PdfMetadata> metadataRepository,
        IUnitOfWork unitOfWork,
        IMinioDownloadService minioDownload,
        IElasticSearchService elasticSearch,
        IPdfExtractorService pdfExtractor,
        ITaggingService taggingService,
        IUserGrpcClient userGrpcClient,
        IEventBus eventBus,
        ILogger<FileUploadedEventConsumer> logger)
    {
        _metadataRepository = metadataRepository;
        _unitOfWork = unitOfWork;
        _minioDownload = minioDownload;
        _elasticSearch = elasticSearch;
        _pdfExtractor = pdfExtractor;
        _taggingService = taggingService;
        _userGrpcClient = userGrpcClient;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<FileUploadedEvent> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        _logger.LogInformation(
            "FileUploadedEvent alındı. FileId: {FileId}, UniqueId: {UniqueId}",
            msg.FileId, msg.UniqueId);

        // ── gRPC ile Kullanıcı Doğrulama (Hybrid Architecture Demo) ───────────
        var userProfile = await _userGrpcClient.GetUserProfileAsync(msg.UserId, ct);
        if (userProfile.Found)
        {
            _logger.LogInformation(
                "[gRPC] Alıcı bilgisi User servisinden doğrulandı: {FirstName} {LastName} ({Email})", 
                userProfile.FirstName, userProfile.LastName, userProfile.Email);
        }
        else
        {
            _logger.LogWarning("[gRPC] Kullanıcı bilgisi bulunamadı. Fallback kullanılıyor.");
        }

        // ── Idempotency: daha önce işlendiyse atla ────────────────────────────
        var alreadyProcessed = await _metadataRepository.ExistsAsync(
            m => m.FileId == msg.FileId, ct);

        if (alreadyProcessed)
        {
            _logger.LogWarning("FileId {FileId} için metadata zaten mevcut, atlandı.", msg.FileId);
            return;
        }

        // ── ADIM 1: MinIO'dan PDF dosyasını indir ────────────────────────────
        _logger.LogInformation("MinIO'dan PDF indiriliyor. URL: {Url}", msg.MinioUrl);
        var pdfBytes = await _minioDownload.DownloadAsBytesAsync(msg.MinioUrl, ct);

        // ── ADIM 2: SHA-256 hash hesapla ─────────────────────────────────────
        var fileHash = ComputeSha256Hash(pdfBytes);
        _logger.LogInformation("SHA-256 hash hesaplandı: {Hash}", fileHash);

        // ── ADIM 3: PDF metadata çıkar ──────────────────────────────────────
        var extractResult = _pdfExtractor.Extract(pdfBytes);

        _logger.LogInformation(
            "PDF metadata çıkarıldı. Sayfa: {Pages}, Yazar: {Author}, Başlık: {Title}",
            extractResult.PageCount, extractResult.Author ?? "–", extractResult.Title ?? "–");

        // ── ADIM 3.1: Etiketleri belirle (Auto-Tagging) ────────────────────
        var tags = await _taggingService.SuggestTagsAsync(extractResult.Content ?? string.Empty);
        _logger.LogInformation("Dosya etiketlendi: {Tags}", string.Join(", ", tags));

        // ── ADIM 4: PostgreSQL'e metadata kaydı oluştur (status: pending) ───
        var metadata = new PdfMetadata
        {
            FileId = msg.FileId,
            UniqueId = msg.UniqueId,
            UserId = msg.UserId,
            FileName = msg.FileName,
            Author = extractResult.Author,
            Title = extractResult.Title,
            Subject = extractResult.Subject,
            Creator = extractResult.Creator,
            PageCount = extractResult.PageCount,
            FileSizeBytes = pdfBytes.LongLength,
            PdfCreationDate = extractResult.CreationDate,
            PdfModificationDate = extractResult.ModificationDate,
            FileHash = fileHash,
            BlockchainStatus = "processing",
            Tags = tags,
            MinioObjectUrl = msg.MinioUrl
        };

        await _metadataRepository.AddAsync(metadata, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("PdfMetadata kaydı oluşturuldu. MetadataId: {Id}", metadata.Id);

        // ── ADIM 5: ElasticSearch'e her sayfayı ayrı index'le (Deep Linking) ──
        foreach (var page in extractResult.Pages)
        {
            var esDoc = new ElasticDocumentDto
            {
                FileId = metadata.FileId,
                UniqueId = metadata.UniqueId,
                UserId = metadata.UserId,
                FileName = metadata.FileName,
                Author = metadata.Author,
                Title = metadata.Title,
                Subject = metadata.Subject,
                PageCount = metadata.PageCount,
                FileSizeBytes = metadata.FileSizeBytes,
                FileHash = metadata.FileHash,
                BlockchainStatus = "processing",
                Content = page.Content,
                PageNumber = page.PageNumber,
                Tags = metadata.Tags,
                UploadedAt = metadata.CreatedAt
            };

            await _elasticSearch.IndexDocumentAsync(esDoc, ct);
        }
        _logger.LogInformation("ElasticSearch index güncellendi (Her sayfa ayrı indexlendi). UniqueId: {UniqueId}", metadata.UniqueId);

        // ── ADIM 6: Blockchain için DocumentProcessedEvent fırlat ───────────
        var processedEvent = new DocumentProcessedEvent(
            metadata.FileId,
            metadata.UserId,
            metadata.UniqueId,
            metadata.FileHash,
            metadata.FileName);

        await _eventBus.PublishAsync(processedEvent, ct);

        _logger.LogInformation(
            "DocumentProcessedEvent fırlatıldı. Blockchain kaydı mikroservis tarafından yapılacak. UniqueId: {UniqueId}",
            metadata.UniqueId);

        // ── ADIM 7: Kullanıcıya Otomatik Bilgilendirme E-postası Gönder ─────────
        if (!string.IsNullOrEmpty(msg.UserEmail))
        {
            var preview = extractResult.Content?.Length > 500 
                ? extractResult.Content[..500] + "..." 
                : extractResult.Content ?? "Metin içeriği okunamadı.";

            var emailBody = $@"
                <div style='font-family: sans-serif; line-height: 1.6; color: #333;'>
                    <h2 style='color: #2c3e50;'>📄 Yeni Belge Sisteme Yüklendi</h2>
                    <p>Merhaba,</p>
                    <p><strong>{msg.FileName}</strong> isimli belgeniz Blockchain destekli sistemimize başarıyla yüklendi ve işlendi.</p>
                    <div style='background: #f8f9fa; padding: 15px; border-left: 4px solid #3498db; margin: 20px 0;'>
                        <h4 style='margin-top: 0;'>📝 Belge Özeti (Önizleme):</h4>
                        <p style='font-style: italic; color: #555;'>{preview}</p>
                    </div>
                    <p>Belgeniz şu an Blockchain ağına kaydedilmek üzere sıraya alındı. İşlem tamamlandığında sistem üzerinden güncel durumu takip edebilirsiniz.</p>
                    <hr style='border: none; border-top: 1px solid #eee; margin: 20px 0;'>
                    <p style='font-size: 0.8em; color: #888;'>Bu e-posta HR Sistemi tarafından otomatik olarak gönderilmiştir.</p>
                </div>";

            var notificationEvent = new SendNotificationEvent
            {
                To = msg.UserEmail,
                Subject = $"📄 Belge Yüklendi: {msg.FileName}",
                Body = emailBody,
                Type = "Email",
                Attachments = new List<MessageAttachment>
                {
                    new MessageAttachment(msg.FileName, msg.MinioUrl, "application/pdf")
                }
            };

            await _eventBus.PublishAsync(notificationEvent, ct);
            _logger.LogInformation("Kullanıcıya bilgilendirme e-postası (SendNotificationEvent) yayınlandı. Tip: Email, Alıcı: {Email}", msg.UserEmail);
        }
    }

    private static string ComputeSha256Hash(byte[] data)
    {
        var hashBytes = SHA256.HashData(data);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }
}
