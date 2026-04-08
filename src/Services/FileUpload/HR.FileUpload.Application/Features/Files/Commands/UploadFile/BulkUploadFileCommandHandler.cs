using HR.FileUpload.Application.DTOs;
using HR.FileUpload.Domain.Entities;
using HR.FileUpload.Application.Interfaces;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using HR.Shared.Messaging.Abstractions;
using MediatR;
using Microsoft.Extensions.Logging;

namespace HR.FileUpload.Application.Features.Files.Commands.UploadFile;

/// <summary>
/// Toplu dosya yükleme işlemini yöneten Handler.
/// Senior Notu: Her dosya için izole bir işlem akışı sunar; böyle bir dosyanın hatası tüm grubu bozmaz (Partial Success).
/// </summary>
public class BulkUploadFileCommandHandler : UploadFileCommandHandler, IRequestHandler<BulkUploadFileCommand, Result<BulkUploadResultDto>>
{
    private readonly ILogger<BulkUploadFileCommandHandler> _bulkLogger;

    public BulkUploadFileCommandHandler(
        IGenericRepository<FileDocument> fileRepository,
        IUnitOfWork unitOfWork,
        IMinioService minioService,
        IUserGrpcClient userGrpcClient,
        IEventBus eventBus,
        ILogger<UploadFileCommandHandler> logger,
        ILogger<BulkUploadFileCommandHandler> bulkLogger) 
        : base(fileRepository, unitOfWork, minioService, userGrpcClient, eventBus, logger)
    {
        _bulkLogger = bulkLogger;
    }

    public async Task<Result<BulkUploadResultDto>> Handle(BulkUploadFileCommand request, CancellationToken cancellationToken)
    {
        var result = new BulkUploadResultDto
        {
            TotalCount = request.Files.Count
        };

        _bulkLogger.LogInformation("Toplu dosya yükleme işlemi başlatıldı. Toplam dosya: {Count}, UserId: {UserId}", 
            request.Files.Count, request.UserId);

        foreach (var fileItem in request.Files)
        {
            // Senior Notu: Her dosya için UploadSingleFileAsync metodunu çağırarak mevcut logic'i reuse ediyoruz.
            var singleResult = await UploadSingleFileAsync(
                request.UserId,
                request.UserEmail,
                fileItem.FileName,
                fileItem.ContentType,
                fileItem.FileSizeBytes,
                fileItem.FileStream,
                cancellationToken);

            var status = new FileUploadStatusDto
            {
                FileName = fileItem.FileName,
                Succeeded = singleResult.Succeeded,
                Message = singleResult.Succeeded ? singleResult.Message : string.Join(", ", singleResult.Errors),
                Data = singleResult.Data
            };

            if (singleResult.Succeeded)
                result.SuccessCount++;
            else
                result.FailureCount++;

            result.FileStatuses.Add(status);
        }

        _bulkLogger.LogInformation("Toplu dosya yükleme tamamlandı. Başarılı: {Success}, Başarısız: {Failure}", 
            result.SuccessCount, result.FailureCount);

        return Result<BulkUploadResultDto>.Success(result, $"{result.SuccessCount} dosya başarıyla yüklendi, {result.FailureCount} dosya hata aldı.");
    }
}
