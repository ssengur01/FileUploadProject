using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.FileUpload.Application.Features.Files.Commands.DeleteFile;

/// <summary>Dosya silme komutu. Hem MinIO'dan hem de DB'den siler.</summary>
public class DeleteFileCommand : IRequest<Result>
{
    public Guid FileId { get; set; }
    /// <summary>JWT'den set edilir — yetki kontrolü için kullanılır.</summary>
    public Guid RequestingUserId { get; set; }
    public bool IsAdmin { get; set; }
}
