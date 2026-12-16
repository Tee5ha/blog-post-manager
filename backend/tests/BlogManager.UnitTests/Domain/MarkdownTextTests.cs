using BlogManager.Domain.Posts;

namespace BlogManager.UnitTests.Domain;

public sealed class MarkdownTextTests
{
    [Fact]
    public void Plain_text_strips_markdown_syntax()
    {
        const string markdown = "## Heading\n\nSome **bold** and _italic_ text with a [link](https://example.com).\n\n```\ncode()\n```";

        MarkdownText.ToPlainText(markdown).ShouldBe("Heading Some bold and italic text with a link.");
    }

    [Fact]
    public void Plain_text_keeps_punctuation_and_identifiers_next_to_inline_code()
    {
        const string markdown = "Retry a `POST /payments`, then check `amount_minor`.\n\n> Quoted *text*.";

        MarkdownText.ToPlainText(markdown).ShouldBe("Retry a POST /payments, then check amount_minor. Quoted text.");
    }

    [Fact]
    public void Excerpt_uses_prose_and_skips_headings_lists_and_quotes()
    {
        const string markdown = "# Title\n\nFirst paragraph.\n\n- list item\n\n> quote\n\nSecond paragraph.";

        MarkdownText.Excerpt(markdown, 300).ShouldBe("First paragraph. Second paragraph.");
    }

    [Fact]
    public void Long_excerpt_ends_at_a_sentence_when_possible()
    {
        var markdown = string.Concat(Enumerable.Repeat("This sentence has some words in it. ", 20));

        var excerpt = MarkdownText.Excerpt(markdown, 120);

        excerpt.Length.ShouldBeLessThanOrEqualTo(120);
        excerpt.ShouldEndWith(".");
    }

    [Fact]
    public void Long_excerpt_without_sentences_ends_with_an_ellipsis()
    {
        var markdown = string.Join(' ', Enumerable.Repeat("word", 200));

        var excerpt = MarkdownText.Excerpt(markdown, 100);

        excerpt.Length.ShouldBeLessThanOrEqualTo(100);
        excerpt.ShouldEndWith("…");
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(220, 1)]
    [InlineData(221, 2)]
    [InlineData(1100, 5)]
    public void Reading_time_rounds_up_at_220_words_per_minute(int words, int minutes)
    {
        MarkdownText.ReadingTimeMinutes(string.Join(' ', Enumerable.Repeat("word", words))).ShouldBe(minutes);
    }
}
