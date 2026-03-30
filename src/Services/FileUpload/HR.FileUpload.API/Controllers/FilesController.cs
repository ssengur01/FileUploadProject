using HR.FileUpload.Application.DTOs;
using HR.FileUpload.Application.Features.Files.Commands.DeleteFile;
using HR.FileUpload.Application.Features.Files.Commands.UploadFile;
using HR.FileUpload.Application.Features.Files.Queries.GetFileById;
using HR.FileUpload.Application.Features.Files.Queries.GetMyFiles;
using HR.FileUpload.Application.Interfaces;
using HR.Shared.Core.Interfaces;
using HR.Shared.Core.Wrappers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HR.FileUpload.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FilesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUser;
    private readonly IMinioService _minioService;

    public FilesController(IMediator mediator, ICurrentUserService currentUser, IMinioService minioService)
    {
        _mediator = mediator;
        _currentUser = currentUser;
        _minioService = minioService;
    }

    
    [HttpPost("upload")]
    [RequestSizeLimit(52_428_800)]
    public async Task<ActionResult<Result<FileDocumentDto>>> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Unauthorized(Result<FileDocumentDto>.Failure("Kimlik doğrulama gerekli."));

        
        var command = new UploadFileCommand
        {
            UserId = _currentUser.UserId.Value,
            UserEmail = _currentUser.Email ?? string.Empty,
            FileStream = file.OpenReadStream(),
            FileName = file.FileName,
            ContentType = file.ContentType,
            FileSizeBytes = file.Length
        };

        var result = await _mediator.Send(command, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }

    
    [HttpGet]
    public async Task<ActionResult<Result<List<FileDocumentDto>>>> GetMyFiles(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Unauthorized();

        var result = await _mediator.Send(new GetMyFilesQuery(_currentUser.UserId.Value), cancellationToken);
        return Ok(result);
    }

    
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Result<FileDocumentDto>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Unauthorized();

        bool isAdmin = _currentUser.Role is "Admin" or "HRManager";
        var result = await _mediator.Send(new GetFileByIdQuery(id, _currentUser.UserId.Value, isAdmin), cancellationToken);
        return result.Succeeded ? Ok(result) : NotFound(result);
    }

    
    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Unauthorized();

        bool isAdmin = _currentUser.Role is "Admin" or "HRManager";
        var fileResult = await _mediator.Send(new GetFileByIdQuery(id, _currentUser.UserId.Value, isAdmin), cancellationToken);

        if (!fileResult.Succeeded || fileResult.Data is null)
            return NotFound(fileResult);

        var stream = await _minioService.DownloadAsync(
            "hr-documents",
            $"{fileResult.Data.UserId}/{fileResult.Data.UniqueId}.pdf",
            cancellationToken);

        return File(stream, "application/pdf", fileResult.Data.FileName);
    }

    
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<Result>> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
            return Unauthorized();

        var command = new DeleteFileCommand
        {
            FileId = id,
            RequestingUserId = _currentUser.UserId.Value,
            IsAdmin = _currentUser.Role == "Admin"
        };

        var result = await _mediator.Send(command, cancellationToken);
        return result.Succeeded ? Ok(result) : BadRequest(result);
    }
}
