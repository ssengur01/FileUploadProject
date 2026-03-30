using HR.FileUpload.Application.DTOs;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.FileUpload.Application.Features.Files.Commands.UploadFile;

/// <summary>
/// JWT ile kimliği doğrulanmış kullanıcının PDF dosyası yüklemesi için komut.
/// IFormFile yerine Stream kullanılır — Application katmanı ASP.NET Core'a bağımlı olmaz.
/// Controller IFormFile'ı açıp StreamData olarak set eder.
/// </summary>
public class UploadFileCommand : IRequest<Result<FileDocumentDto>>
{
    /// <summary>JWT'den set edilir — asla client'tan alınmaz.</summary>
    public Guid UserId { get; set; }
    public string UserEmail { get; set; } = default!;

    public Stream FileStream { get; set; } = default!;
    public string FileName { get; set; } = default!;
    public string ContentType { get; set; } = default!;
    public long FileSizeBytes { get; set; }
}
