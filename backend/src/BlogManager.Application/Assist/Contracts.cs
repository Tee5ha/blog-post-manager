namespace BlogManager.Application.Assist;

public sealed record SuggestionRequest(string? Title, string? Content);

public sealed record ContentSuggestions(
    IReadOnlyList<string> TitleSuggestions,
    string Excerpt,
    IReadOnlyList<string> Tags,
    string Source);

public static class SuggestionSources
{
    public const string Llm = "llm";
    public const string Heuristic = "heuristic";
}

public interface IContentAssistant
{
    Task<ContentSuggestions> SuggestAsync(SuggestionRequest request, CancellationToken cancellationToken);
}

public interface IAssistService
{
    Task<ContentSuggestions> SuggestAsync(SuggestionRequest request, CancellationToken cancellationToken);
}
