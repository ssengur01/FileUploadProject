using HR.FileUpload.Application.DTOs;
using HR.FileUpload.Domain.Entities;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.FileUpload.Application.Features.Files.Queries.GetMyFiles;

public class GetMyFilesQueryHandler : IRequestHandler<GetMyFilesQuery, Result<List<FileDocumentDto>>>
{
    private readonly IGenericRepository<FileDocument> _fileRepository;

    public GetMyFilesQueryHandler(IGenericRepository<FileDocument> fileRepository)
    {
        _fileRepository = fileRepository;
    }

    public async Task<Result<List<FileDocumentDto>>> Handle(GetMyFilesQuery request, CancellationToken cancellationToken)
    {
        var files = await _fileRepository.FindAsync(
            f => f.UserId == request.UserId,
            cancellationToken);

        var dtos = files
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => f.ToDto())
            .ToList();

        return Result<List<FileDocumentDto>>.Success(dtos);
    }
}
