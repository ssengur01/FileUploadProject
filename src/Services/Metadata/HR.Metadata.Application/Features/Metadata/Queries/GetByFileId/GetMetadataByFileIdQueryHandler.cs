using HR.Metadata.Application.DTOs;
using HR.Metadata.Domain.Entities;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.GetByFileId;

public class GetMetadataByFileIdQueryHandler : IRequestHandler<GetMetadataByFileIdQuery, Result<PdfMetadataDto>>
{
    private readonly IGenericRepository<PdfMetadata> _repository;

    public GetMetadataByFileIdQueryHandler(IGenericRepository<PdfMetadata> repository)
    {
        _repository = repository;
    }

    public async Task<Result<PdfMetadataDto>> Handle(GetMetadataByFileIdQuery request, CancellationToken cancellationToken)
    {
        var results = await _repository.FindAsync(m => m.FileId == request.FileId, cancellationToken);
        var metadata = results.FirstOrDefault();

        return metadata is null
            ? Result<PdfMetadataDto>.Failure("Metadata bulunamadı.")
            : Result<PdfMetadataDto>.Success(metadata.ToDto());
    }
}
