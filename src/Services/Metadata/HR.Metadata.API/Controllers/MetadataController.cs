using HR.Metadata.Application.DTOs;
using HR.Metadata.Application.Features.Metadata.Queries.Analytics;
using HR.Metadata.Application.Features.Metadata.Queries.GetByFileId;
using HR.Metadata.Application.Features.Metadata.Queries.Search;
using HR.Metadata.Application.Features.Metadata.Queries.Verify;
using HR.Metadata.Application.Interfaces;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HR.Metadata.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MetadataController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUser;

    public MetadataController(IMediator mediator, ICurrentUserService currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    
    [HttpGet("{fileId:guid}")]
    public async Task<ActionResult<Result<PdfMetadataDto>>> GetByFileId(Guid fileId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetMetadataByFileIdQuery(fileId), cancellationToken);
        return result.Succeeded ? Ok(result) : NotFound(result);
    }

    [HttpGet("search")]
    public async Task<ActionResult<Result<List<ElasticSearchResultDto>>>> Search(
        [FromQuery] string q,
        [FromQuery] int take = 20,
        CancellationToken cancellationToken = default)
    {
        if (_currentUser.UserId == null) return Unauthorized();
        var result = await _mediator.Send(new SearchMetadataQuery(q, take, _currentUser.UserId), cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

 
    [HttpGet("verify/{uniqueId}")]
    public async Task<ActionResult<Result<VerifyResultDto>>> Verify(string uniqueId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new VerifyBlockchainQuery(uniqueId), cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("summary/{uniqueId}")]
    public async Task<ActionResult<Result<string>>> Summary(string uniqueId, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new Application.Features.Metadata.Queries.Summary.GetDocumentSummaryQuery(uniqueId), cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics()
    {
        if (_currentUser.UserId == null) return Unauthorized();
        var result = await _mediator.Send(new GetAnalyticsQuery(_currentUser.UserId));
        return Ok(result);
    }

    [HttpPost("sync")]
    public async Task<IActionResult> Sync(CancellationToken cancellationToken)
    {
        if (_currentUser.UserId == null) return Unauthorized();
        var result = await _mediator.Send(new Application.Features.Metadata.Commands.SyncMetadata.SyncMetadataCommand(_currentUser.UserId.Value), cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    [HttpPost("sync-ghost-data")]
    public async Task<ActionResult<Result>> SyncGhostData([FromBody] HR.Metadata.Application.Features.Metadata.Commands.CleanGhostData.CleanGhostDataCommand command, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }
}
