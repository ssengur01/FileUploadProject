using HR.Metadata.Application.DTOs;
using HR.Metadata.Application.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.Search;

/// <summary>ElasticSearch üzerinde full-text arama. q parametresi: fileName, author, title veya uniqueId üzerinde arar.</summary>
public record SearchMetadataQuery(string Query, int Take = 20, Guid? UserId = null) : IRequest<Result<List<ElasticSearchResultDto>>>;
