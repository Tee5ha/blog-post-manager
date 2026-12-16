using BlogManager.Application.Assist;
using FluentValidation;
using NSubstitute;

namespace BlogManager.UnitTests.Assist;

public sealed class AssistServiceTests
{
    private readonly IContentAssistant _assistant = Substitute.For<IContentAssistant>();

    private AssistService Service => new(_assistant, new SuggestionRequestValidator());

    [Fact]
    public async Task Short_content_is_rejected_before_calling_the_assistant()
    {
        await Should.ThrowAsync<ValidationException>(() => Service.SuggestAsync(new SuggestionRequest(null, "too short"), TestContext.Current.CancellationToken));
        await _assistant.DidNotReceive().SuggestAsync(Arg.Any<SuggestionRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Input_is_trimmed_before_it_reaches_the_assistant()
    {
        await Service.SuggestAsync(new SuggestionRequest("  Title  ", "  Content that is long enough to pass.  "), TestContext.Current.CancellationToken);

        await _assistant.Received(1).SuggestAsync(
            new SuggestionRequest("Title", "Content that is long enough to pass."),
            Arg.Any<CancellationToken>());
    }
}
