using HR.Metadata.Application.DTOs;
using HR.Shared.Core.Wrappers;
using MediatR;

namespace HR.Metadata.Application.Features.Metadata.Queries.Verify;

/// <summary>UniqueId ile Blockchain'deki hash'i DB'deki hash ile karşılaştırır.</summary>
public record VerifyBlockchainQuery(string UniqueId) : IRequest<Result<VerifyResultDto>>;
