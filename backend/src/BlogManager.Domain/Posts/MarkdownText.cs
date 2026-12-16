using System.Text.RegularExpressions;

namespace BlogManager.Domain.Posts;

public static partial class MarkdownText
{
    public const int WordsPerMinute = 220;

    public static string ToPlainText(string markdown)
    {
        var text = CodeFence().Replace(markdown, " ");
        text = Image().Replace(text, " ");
        text = Link().Replace(text, "$1");
        text = Syntax().Replace(text, " ");
        text = InlineMarker().Replace(text, string.Empty);
        return Whitespace().Replace(text, " ").Trim();
    }

    public static int CountWords(string markdown) =>
        ToPlainText(markdown).Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    public static int ReadingTimeMinutes(string markdown) =>
        Math.Max(1, (int)Math.Ceiling(CountWords(markdown) / (double)WordsPerMinute));

    public static string Excerpt(string markdown, int maxLength)
    {
        var prose = string.Join(' ', ProseParagraphs(markdown));
        var text = ToPlainText(prose.Length > 0 ? prose : markdown);
        if (text.Length <= maxLength)
        {
            return text;
        }

        var cut = text[..(maxLength - 1)];
        var lastSentence = cut.LastIndexOfAny(['.', '!', '?']);
        if (lastSentence >= maxLength / 2)
        {
            return cut[..(lastSentence + 1)];
        }

        var lastSpace = cut.LastIndexOf(' ');
        return (lastSpace > 0 ? cut[..lastSpace] : cut).TrimEnd(',', ';', ':') + "…";
    }

    private static IEnumerable<string> ProseParagraphs(string markdown)
    {
        var withoutCode = CodeFence().Replace(markdown.Replace("\r\n", "\n", StringComparison.Ordinal), "\n\n");
        return BlankLine().Split(withoutCode)
            .Select(block => block.Trim())
            .Where(block => block.Length > 0 && !NonProseBlock().IsMatch(block));
    }

    [GeneratedRegex(@"```[\s\S]*?```")]
    private static partial Regex CodeFence();

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)")]
    private static partial Regex Image();

    [GeneratedRegex(@"\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"(^|\s)#{1,6}\s|^\s*>\s?|^\s*[-+*]\s|^\s*\d+\.\s|\|", RegexOptions.Multiline)]
    private static partial Regex Syntax();

    [GeneratedRegex(@"[`*~]|(?<!\w)_|_(?!\w)")]
    private static partial Regex InlineMarker();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex BlankLine();

    [GeneratedRegex(@"^(#{1,6}\s|>|\||[-+*]\s|\d+\.\s|!\[)")]
    private static partial Regex NonProseBlock();
}
