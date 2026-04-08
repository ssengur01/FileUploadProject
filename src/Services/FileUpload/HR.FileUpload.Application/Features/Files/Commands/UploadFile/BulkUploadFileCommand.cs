using HR.FileUpload.Application.DTOs;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.FileUpload.Application.Features.Files.Commands.UploadFile;

/// <summary>
/// Toplu dosya yükleme isteği için öğe modeli.
/// </summary>
public record BulkUploadItem(
    string FileName,
    string ContentType,
    long FileSizeBytes,
    Stream FileStream);

/// <summary>
/// Çoklu dosya yükleme komutu. Senior Notu: Tekil yükleme mantığının toplu hale getirilmiş versiyonudur.
/// </summary>
public class BulkUploadFileCommand : IRequest<Result<BulkUploadResultDto>>
{
    public Guid UserId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public List<BulkUploadItem> Files { get; set; } = new();
}
