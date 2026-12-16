using System.Globalization;
using System.Text.RegularExpressions;
using BlogManager.Application.Assist;
using BlogManager.Domain.Posts;

namespace BlogManager.Infrastructure.Assist;

public sealed partial class HeuristicContentAssistant : IContentAssistant
{
    private const int TitleWeight = 3;

    private static readonly HashSet<string> StopWords = new(
        """
        about above after again against also although always among another anyone anything around because been before
        being below between both cannot could does doing done down during each either else enough even ever every
        first from further gets give given goes going have having here hers herself himself however into itself just
        keep know last less like made make many might more most much must myself need never next none often once only
        other others ours ourselves over own same should since some something still such than that their theirs them
        themselves then there these they thing things this those though through together under until upon very want
        well were what whatever when where whether which while whom whose will with within without would your yours
        yourself yourselves really quite rather same each every
        """.Split((char[])[' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries),
        StringComparer.Ordinal);

    public Task<ContentSuggestions> SuggestAsync(SuggestionRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(Suggest(request.Title, request.Content ?? string.Empty));

    public static ContentSuggestions Suggest(string? title, string content)
    {
        var keywords = Keywords(title, content);
        return new ContentSuggestions(
            Titles(title, content, keywords),
            SuggestionRules.CleanExcerpt(content),
            SuggestionRules.CleanTags(keywords),
            SuggestionSources.Heuristic);
    }

    private static List<string> Keywords(string? title, string content)
    {
        var scores = new Dictionary<string, (int Score, int FirstSeen)>(StringComparer.Ordinal);
        var position = 0;

        void Count(string text, int weight)
        {
            foreach (Match match in Word().Matches(text.ToLowerInvariant()))
            {
                var word = match.Value;
                if (word.Length < 4 || StopWords.Contains(word) || !Tag.IsValid(word))
                {
                    continue;
                }

                scores[word] = scores.TryGetValue(word, out var existing)
                    ? (existing.Score + weight, existing.FirstSeen)
                    : (weight, position++);
            }
        }

        Count(title ?? string.Empty, TitleWeight);
        Count(MarkdownText.ToPlainText(content), 1);

        return [.. scores
            .OrderByDescending(entry => entry.Value.Score)
            .ThenBy(entry => entry.Value.FirstSeen)
            .Select(entry => entry.Key)];
    }

    private static IReadOnlyList<string> Titles(string? title, string content, List<string> keywords)
    {
        var textInfo = CultureInfo.InvariantCulture.TextInfo;
        var candidates = new List<string?>();

        var heading = Heading().Match(content);
        if (heading.Success)
        {
            candidates.Add(heading.Groups["text"].Value);
        }

        if (!string.IsNullOrWhiteSpace(title))
        {
            candidates.Add(textInfo.ToTitleCase(title.Trim().ToLowerInvariant()));
        }

        if (keywords.Count > 0)
        {
            var first = textInfo.ToTitleCase(keywords[0]);
            candidates.Add($"Why {first} Matters");
            if (keywords.Count > 1)
            {
                candidates.Add($"A Practical Guide to {first} and {textInfo.ToTitleCase(keywords[1])}");
            }
        }

        var firstSentence = MarkdownText.Excerpt(content, 90).TrimEnd('.', '…');
        candidates.Add(firstSentence);

        return SuggestionRules.CleanTitles(candidates, title);
    }

    [GeneratedRegex(@"[a-z][a-z0-9-]*[a-z0-9]")]
    private static partial Regex Word();

    [GeneratedRegex(@"^#{1,3}\s+(?<text>.+)$", RegexOptions.Multiline)]
    private static partial Regex Heading();
}
