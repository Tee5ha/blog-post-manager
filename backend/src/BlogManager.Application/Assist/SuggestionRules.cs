using BlogManager.Domain.Posts;

namespace BlogManager.Application.Assist;

public static class SuggestionRules
{
    public const int MaxTitles = 3;

    public static IReadOnlyList<string> CleanTitles(IEnumerable<string?> candidates, string? currentTitle) =>
        [.. candidates
            .Select(t => t?.Trim() ?? string.Empty)
            .Where(t => t.Length is >= Post.TitleMinLength and <= Post.TitleMaxLength)
            .Where(t => !string.Equals(t, currentTitle?.Trim(), StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxTitles)];

    public static IReadOnlyList<string> CleanTags(IEnumerable<string?> candidates) =>
        [.. candidates
            .Select(Tag.Normalize)
            .Select(t => t.Replace(' ', '-'))
            .Where(Tag.IsValid)
            .Distinct(StringComparer.Ordinal)
            .Take(Post.MaxTags)];

    public static string CleanExcerpt(string? excerpt) =>
        string.IsNullOrWhiteSpace(excerpt) ? string.Empty : MarkdownText.Excerpt(excerpt.Trim(), Post.ExcerptMaxLength);
}
