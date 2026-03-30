using HR.Metadata.Application.Interfaces;

namespace HR.Metadata.Application.Interfaces;

public interface ITaggingService
{
    Task<List<string>> SuggestTagsAsync(string content);
    Task<string> GenerateSummaryAsync(string content);
}
