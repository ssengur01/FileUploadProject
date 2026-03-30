using HR.Metadata.Application.DTOs;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.GetByFileId;

/// <summary>FileId'ye göre metadata getirir.</summary>
public record GetMetadataByFileIdQuery(Guid FileId) : IRequest<Result<PdfMetadataDto>>;
