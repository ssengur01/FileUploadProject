using HR.Shared.Core.Interfaces;
using HR.Shared.Contracts.Events;
using HR.FileUpload.Domain.Entities;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace HR.FileUpload.Application.Consumers;

public class FileUploadBlockchainConfirmedEventConsumer : IConsumer<BlockchainConfirmedEvent>
{
    private readonly IGenericRepository<FileDocument> _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<FileUploadBlockchainConfirmedEventConsumer> _logger;

    public FileUploadBlockchainConfirmedEventConsumer(
        IGenericRepository<FileDocument> repository, 
        IUnitOfWork unitOfWork,
        ILogger<FileUploadBlockchainConfirmedEventConsumer> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<BlockchainConfirmedEvent> context)
    {
        var message = context.Message;
        _logger.LogInformation("FileUpload API received BlockchainConfirmedEvent for FileId: {FileId}", message.FileId);

        var file = await _repository.GetByIdAsync(message.FileId);
        if (file is null)
        {
            _logger.LogWarning("File not found in FileUpload DB for FileId: {FileId}", message.FileId);
            return;
        }

        
        file.BlockchainStatus = message.Status.ToLowerInvariant(); 
        await _repository.UpdateAsync(file);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("FileUpload DB state updated to {Status} for FileId: {FileId}", file.BlockchainStatus, message.FileId);
    }
}
