using HR.FileUpload.Application.Interfaces;
using HR.FileUpload.Domain.Entities;
using HR.Shared.Contracts.Events;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.Shared.Messaging.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace HR.FileUpload.Application.Features.Files.Commands.DeleteFile;

public class DeleteFileCommandHandler : IRequestHandler<DeleteFileCommand, Result>
{
    private readonly IGenericRepository<FileDocument> _fileRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMinioService _minioService;
    private readonly IEventBus _eventBus;
    private readonly ILogger<DeleteFileCommandHandler> _logger;

    public DeleteFileCommandHandler(
        IGenericRepository<FileDocument> fileRepository,
        IUnitOfWork unitOfWork,
        IMinioService minioService,
        IEventBus eventBus,
        ILogger<DeleteFileCommandHandler> logger)
    {
        _fileRepository = fileRepository;
        _unitOfWork = unitOfWork;
        _minioService = minioService;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteFileCommand request, CancellationToken cancellationToken)
    {
        var file = await _fileRepository.GetByIdAsync(request.FileId, cancellationToken);

        if (file is null)
            return Result.Failure("Dosya bulunamadı.");

        // Yetki kontrolü
        if (!request.IsAdmin && file.UserId != request.RequestingUserId)
            return Result.Failure("Bu dosyayı silme yetkiniz bulunmamaktadır.");

        try
        {
            // MinIO'dan sil
            try
            {
                await _minioService.DeleteAsync(file.MinioBucketName, file.MinioObjectName, cancellationToken);
                _logger.LogInformation("Dosya MinIO'dan silindi. Bucket: {Bucket}, Object: {Object}", file.MinioBucketName, file.MinioObjectName);
            }
            catch (Exception ex)
            {
                // Senior Notu: MinIO silme hatası, sistemin geri kalanını bloklamamalı. 
                // "Eventual Consistency" gereği dosya DB'den silinmeli ve event yayınlanmalı.
                _logger.LogWarning(ex, "MinIO silme işlemi başarısız, DB kaydı yine de silinecek. FileId: {FileId}", file.Id);
            }

            // DB'den soft delete
            await _fileRepository.DeleteAsync(file, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Metadata servisine haber ver (ElasticSearch'ten silinmesi için)
            try
            {
                await _eventBus.PublishAsync(new FileDeletedEvent(file.Id, file.UniqueId), cancellationToken);
                _logger.LogInformation("FileDeletedEvent yayınlandı. UniqueId: {UniqueId}", file.UniqueId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FileDeletedEvent yayınlanırken hata oluştu. UniqueId: {UniqueId}", file.UniqueId);
                // Not: EventBus hatası durumunda DB işlemi commit edildiği için işlem başarılı sayılabilir 
                // ama bir "Outbox Pattern" yoksa veri tutarsızlığı riski loglanmalıdır.
            }

            return Result.Success("Dosya başarıyla silindi.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Dosya silme işlemi sırasında beklenmedik sistem hatası. FileId: {FileId}", request.FileId);
            return Result.Failure("Dosya silinirken beklenmedik bir sistem hatası oluştu.");
        }
    }
}
