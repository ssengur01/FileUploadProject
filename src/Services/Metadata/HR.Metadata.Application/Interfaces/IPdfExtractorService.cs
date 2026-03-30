using System.Collections.Generic;

namespace HR.Metadata.Application.Interfaces;

/// <summary>PDF bayt dizisinden metadata çıkarma işlemi için soyutlama.</summary>
public interface IPdfExtractorService
{
    PdfExtractionResult Extract(byte[] pdfBytes);
}

/// <summary>PdfPig'den çıkarılan veriler. Tüm alanlar nullable — bozuk/şifreli PDF'lerde null olabilir.</summary>
public record PdfExtractionResult(
    int PageCount,
    string? Author,
    string? Title,
    string? Subject,
    string? Creator,
    DateTime? CreationDate,
    DateTime? ModificationDate,
    string? Content,
    List<PdfPageResult> Pages);

/// <summary>PDF sayfası için metin ve sayfa numarası.</summary>
public record PdfPageResult(int PageNumber, string Content);
