using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Commands.SyncMetadata;

public class SyncMetadataCommand : IRequest<Result<string>>
{
    // Bu command parametre almaz, login olan kullanıcının tüm verilerini senkronize eder.
    public Guid UserId { get; set; }

    public SyncMetadataCommand(Guid userId)
    {
        UserId = userId;
    }
}
