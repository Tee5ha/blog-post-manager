using BlogManager.Application.Assist;
using BlogManager.Domain.Posts;
using BlogManager.Infrastructure.Assist;

namespace BlogManager.UnitTests.Assist;

public sealed class HeuristicContentAssistantTests
{
    private const string Content = """
        ## Ledgers and reconciliation

        A ledger records every payment twice. Payment teams reconcile the ledger against bank statements
        every day, because a ledger that drifts from the bank is a ledger nobody trusts. Reconciliation
        catches payment errors early, and early is cheap.
        """;

    [Fact]
    public async Task Suggestions_come_from_the_content_and_follow_the_tag_rules()
    {
        var result = await new HeuristicContentAssistant().SuggestAsync(new SuggestionRequest("Ledger basics", Content), TestContext.Current.CancellationToken);

        result.Source.ShouldBe(SuggestionSources.Heuristic);
        result.Tags.ShouldNotBeEmpty();
        result.Tags.Count.ShouldBeLessThanOrEqualTo(Post.MaxTags);
        result.Tags.ShouldAllBe(tag => Tag.IsValid(tag));
        result.Tags[0].ShouldBe("ledger");
        result.Tags.ShouldNotContain("because");
        result.Excerpt.ShouldStartWith("A ledger records every payment twice.");
        result.Excerpt.Length.ShouldBeLessThanOrEqualTo(Post.ExcerptMaxLength);
    }

    [Fact]
    public void Title_suggestions_are_distinct_valid_and_never_the_current_title()
    {
        var result = HeuristicContentAssistant.Suggest("Ledgers and reconciliation", Content);

        result.TitleSuggestions.Count.ShouldBeInRange(1, SuggestionRules.MaxTitles);
        result.TitleSuggestions.ShouldNotContain(t => string.Equals(t, "Ledgers and reconciliation", StringComparison.OrdinalIgnoreCase));
        result.TitleSuggestions.ShouldBeUnique();
        result.TitleSuggestions.ShouldAllBe(t => t.Length >= Post.TitleMinLength && t.Length <= Post.TitleMaxLength);
    }

    [Fact]
    public void Works_without_a_title()
    {
        var result = HeuristicContentAssistant.Suggest(null, "Plain words about budgeting and saving money every month for budgeting.");

        result.TitleSuggestions.ShouldNotBeEmpty();
        result.Tags.ShouldContain("budgeting");
    }
}
