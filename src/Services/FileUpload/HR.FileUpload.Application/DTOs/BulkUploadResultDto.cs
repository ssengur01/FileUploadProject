namespace HR.FileUpload.Application.DTOs;

/// <summary>
/// Toplu yükleme işlemindeki her bir dosyanın özel durumunu temsil eder.
/// </summary>
public class FileUploadStatusDto
{
    public string FileName { get; set; } = string.Empty;
    public bool Succeeded { get; set; }
    public string? Message { get; set; }
    public FileDocumentDto? Data { get; set; }
}

/// <summary>
/// Toplu dosya yükleme işleminin genel özet raporu.
/// </summary>
public class BulkUploadResultDto
{
    public int TotalCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public List<FileUploadStatusDto> FileStatuses { get; set; } = new();
}
