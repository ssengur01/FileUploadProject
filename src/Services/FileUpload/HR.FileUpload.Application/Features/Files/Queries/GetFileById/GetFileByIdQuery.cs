using HR.FileUpload.Application.DTOs;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.FileUpload.Application.Features.Files.Queries.GetFileById;

/// <summary>Belirli bir dosyanın detayını getirir.</summary>
public record GetFileByIdQuery(Guid FileId, Guid RequestingUserId, bool IsAdmin) : IRequest<Result<FileDocumentDto>>;
