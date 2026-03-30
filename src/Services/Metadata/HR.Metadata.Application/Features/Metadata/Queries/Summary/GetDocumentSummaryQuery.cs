using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.Summary;

public class GetDocumentSummaryQuery : IRequest<Result<string>>
{
    public string UniqueId { get; set; }

    public GetDocumentSummaryQuery(string uniqueId)
    {
        UniqueId = uniqueId;
    }
}
