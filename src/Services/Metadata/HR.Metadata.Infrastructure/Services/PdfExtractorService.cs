using System.Collections.Generic;
using HR.Metadata.Application.Interfaces;
using UglyToad.PdfPig;

namespace HR.Metadata.Infrastructure.Services;

/// <summary>PdfPig kütüphanesi (1.7.x) ile PDF metadata çıkarma.</summary>
public class PdfExtractorService : IPdfExtractorService
{
    public PdfExtractionResult Extract(byte[] pdfBytes)
    {
        try
        {
            using var document = PdfDocument.Open(pdfBytes);
            var info = document.Information;

            // Extract text from all pages
            var contentBuilder = new System.Text.StringBuilder();
            var pages = new List<PdfPageResult>();

            foreach (var page in document.GetPages())
            {
                var text = page.Text;
                if (!string.IsNullOrWhiteSpace(text))
                {
                    contentBuilder.AppendLine(text);
                    pages.Add(new PdfPageResult(page.Number, text));
                }
            }

            return new PdfExtractionResult(
                document.NumberOfPages,
                info.Author,
                info.Title,
                info.Subject,
                info.Creator,
                null, 
                null,
                contentBuilder.ToString(),
                pages
            );
        }
        catch
        {
            return new PdfExtractionResult(0, null, null, null, null, null, null, null, new List<PdfPageResult>());
        }
    }
}
