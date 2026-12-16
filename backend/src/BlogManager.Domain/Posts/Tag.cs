using System.Text.RegularExpressions;
using BlogManager.Domain.Common;

namespace BlogManager.Domain.Posts;

public sealed partial class Tag
{
    public const int MinLength = 2;
    public const int MaxLength = 30;

    private readonly List<Post> _posts = [];

    private Tag()
    {
    }

    public Tag(string name)
    {
        var normalized = Normalize(name);
        if (!IsValid(normalized))
        {
            throw new DomainException("tags", $"Tag '{name}' must be {MinLength}-{MaxLength} characters of lowercase letters, digits or hyphens.");
        }

        Name = normalized;
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = null!;

    public IReadOnlyCollection<Post> Posts => _posts;

    public static string Normalize(string? name) => (name ?? string.Empty).Trim().ToLowerInvariant();

    public static bool IsValid(string normalized) =>
        normalized.Length is >= MinLength and <= MaxLength && TagPattern().IsMatch(normalized);

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex TagPattern();
}
