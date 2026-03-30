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

        // MinIO'dan sil
        try
        {
            await _minioService.DeleteAsync(file.MinioBucketName, file.MinioObjectName, cancellationToken);
            _logger.LogInformation("Dosya MinIO'dan silindi. Bucket: {Bucket}, Object: {Object}", file.MinioBucketName, file.MinioObjectName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MinIO silme işlemi başarısız, DB kaydı yine de silinecek. FileId: {FileId}", file.Id);
        }

        // DB'den soft delete
        await _fileRepository.DeleteAsync(file, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Metadata servisine haber ver (ElasticSearch'ten silinmesi için)
        await _eventBus.PublishAsync(new FileDeletedEvent(file.Id, file.UniqueId), cancellationToken);
        _logger.LogInformation("FileDeletedEvent yayınlandı. UniqueId: {UniqueId}", file.UniqueId);

        return Result.Success("Dosya başarıyla silindi.");
    }
}
