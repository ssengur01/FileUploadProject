using HR.FileUpload.Application.DTOs;
using HR.FileUpload.Application.Interfaces;
using HR.FileUpload.Domain.Entities;
using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.Shared.Messaging.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace HR.FileUpload.Application.Features.Files.Commands.UploadFile;

public class UploadFileCommandHandler : IRequestHandler<UploadFileCommand, Result<FileDocumentDto>>
{
    private readonly IGenericRepository<FileDocument> _fileRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMinioService _minioService;
    private readonly IUserGrpcClient _userGrpcClient;
    private readonly IEventBus _eventBus;
    private readonly ILogger<UploadFileCommandHandler> _logger;

    private const long MaxFileSizeBytes = 50L * 1024 * 1024; // 50 MB
    private static readonly string[] AllowedContentTypes = { "application/pdf" };
    private static readonly string[] AllowedExtensions = { ".pdf" };

    public UploadFileCommandHandler(
        IGenericRepository<FileDocument> fileRepository,
        IUnitOfWork unitOfWork,
        IMinioService minioService,
        IUserGrpcClient userGrpcClient,
        IEventBus eventBus,
        ILogger<UploadFileCommandHandler> logger)
    {
        _fileRepository = fileRepository;
        _unitOfWork = unitOfWork;
        _minioService = minioService;
        _userGrpcClient = userGrpcClient;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<Result<FileDocumentDto>> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        return await UploadSingleFileAsync(
            request.UserId,
            request.UserEmail,
            request.FileName,
            request.ContentType,
            request.FileSizeBytes,
            request.FileStream,
            cancellationToken);
    }

    /// <summary>
    /// Senior Notu: Tekil dosya yükleme mantığını, toplu işlemler tarafından da çağrılabilecek şekilde standardize ettik.
    /// </summary>
    public async Task<Result<FileDocumentDto>> UploadSingleFileAsync(
        Guid userId,
        string userEmail,
        string fileName,
        string contentType,
        long fileSizeBytes,
        Stream? fileStream,
        CancellationToken cancellationToken)
    {
        // ── 1. Doğrulama ──────────────────────────────────────────────────────
        if (fileStream is null || fileSizeBytes == 0)
            return Result<FileDocumentDto>.Failure("Dosya boş veya seçilmedi.");

        if (fileSizeBytes > MaxFileSizeBytes)
            return Result<FileDocumentDto>.Failure($"Dosya boyutu {MaxFileSizeBytes / 1024 / 1024}MB'ı aşamaz.");

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return Result<FileDocumentDto>.Failure("Sadece PDF dosyaları kabul edilmektedir.");

        if (!AllowedContentTypes.Contains(contentType.ToLowerInvariant()))
            return Result<FileDocumentDto>.Failure("Geçersiz içerik türü. Sadece PDF kabul edilmektedir.");

        // ── 1.1 Aynı isimde dosya kontrolü (Idempotency Garantisi) ─────────────
        var alreadyExists = await _fileRepository.ExistsAsync(f => f.UserId == userId && f.FileName == fileName, cancellationToken);
        if (alreadyExists)
            return Result<FileDocumentDto>.Failure($"\"{fileName}\" isimli dosya zaten mevcut. Yükleme atlandı.");

        try
        {
            // ── 2. UniqueId üret ──────────────────────────────────────────────────
            var uniqueId = $"DOC-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..24];

            // ── 3. MinIO bucket ve nesne adları ──────────────────────────────────
            var bucketName = "hr-documents";
            var objectName = $"{userId}/{uniqueId}.pdf";

            // ── 4. MinIO'ya yükle ────────────────────────────────────────────────
            await _minioService.EnsureBucketExistsAsync(bucketName, cancellationToken);
            var minioUrl = await _minioService.UploadAsync(
                fileStream, contentType, fileSizeBytes,
                bucketName, objectName, cancellationToken);

            _logger.LogInformation("Dosya MinIO'ya yüklendi. Bucket: {Bucket}, Object: {Object}", bucketName, objectName);

            // ── 5. PostgreSQL'e kayıt ─────────────────────────────────────────────
            var fileDocument = new FileDocument
            {
                UniqueId = uniqueId,
                UserId = userId,
                FileName = fileName,
                ContentType = contentType,
                FileSizeBytes = fileSizeBytes,
                MinioObjectUrl = minioUrl,
                MinioBucketName = bucketName,
                MinioObjectName = objectName,
                BlockchainStatus = BlockchainStatusValues.Pending
            };

            await _fileRepository.AddAsync(fileDocument, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Dosya kaydı oluşturuldu. FileId: {FileId}, UniqueId: {UniqueId}",
                fileDocument.Id, fileDocument.UniqueId);

            // ── 6. gRPC ile güncel kullanıcı bilgilerini al ───────────────────────
            var email = userEmail; // Fallback
            try
            {
                var userProfile = await _userGrpcClient.GetUserProfileAsync(userId, cancellationToken);
                if (userProfile.Found)
                {
                    email = userProfile.Email;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[gRPC] Kullanıcı bilgisi alınırken hata oluştu, fallback kullanılıyor: {Email}", email);
            }

            // ── 7. Kafka'ya FileUploadedEvent publish et ───────────────────────
            var uploadedEvent = new FileUploadedEvent(
                fileDocument.Id, fileDocument.UniqueId, fileDocument.UserId,
                fileDocument.FileName, fileDocument.MinioObjectUrl, email);

            await _eventBus.PublishAsync(uploadedEvent, cancellationToken);
            _logger.LogInformation("FileUploadedEvent yayınlandı. EventId: {EventId}", uploadedEvent.EventId);

            return Result<FileDocumentDto>.Success(fileDocument.ToDto(), "Dosya başarıyla yüklendi.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Dosya yükleme işlemi sırasında beklenmedik hata. FileName: {FileName}, UserId: {UserId}", 
                fileName, userId);
            
            return Result<FileDocumentDto>.Failure($"{fileName} yüklenirken beklenmedik bir sistem hatası oluştu. Lütfen teknik ekiple iletişime geçin.");
        }
    }
}

