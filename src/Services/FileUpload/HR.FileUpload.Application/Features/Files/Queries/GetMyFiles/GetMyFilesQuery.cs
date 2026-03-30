using HR.FileUpload.Application.DTOs;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.FileUpload.Application.Features.Files.Queries.GetMyFiles;

/// <summary>Kimliği doğrulanmış kullanıcının kendi dosyalarını listeler.</summary>
public record GetMyFilesQuery(Guid UserId) : IRequest<Result<List<FileDocumentDto>>>;
