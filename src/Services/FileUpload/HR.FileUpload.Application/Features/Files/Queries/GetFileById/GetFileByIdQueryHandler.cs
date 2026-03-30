using HR.FileUpload.Application.DTOs;
using HR.FileUpload.Domain.Entities;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.FileUpload.Application.Features.Files.Queries.GetFileById;

public class GetFileByIdQueryHandler : IRequestHandler<GetFileByIdQuery, Result<FileDocumentDto>>
{
    private readonly IGenericRepository<FileDocument> _fileRepository;

    public GetFileByIdQueryHandler(IGenericRepository<FileDocument> fileRepository)
    {
        _fileRepository = fileRepository;
    }

    public async Task<Result<FileDocumentDto>> Handle(GetFileByIdQuery request, CancellationToken cancellationToken)
    {
        var file = await _fileRepository.GetByIdAsync(request.FileId, cancellationToken);

        if (file is null)
            return Result<FileDocumentDto>.Failure("Dosya bulunamadı.");

        // Yetki kontrolü: Admin değilse sadece kendi dosyasına erişebilir
        if (!request.IsAdmin && file.UserId != request.RequestingUserId)
            return Result<FileDocumentDto>.Failure("Bu dosyaya erişim yetkiniz bulunmamaktadır.");

        return Result<FileDocumentDto>.Success(file.ToDto());
    }
}
