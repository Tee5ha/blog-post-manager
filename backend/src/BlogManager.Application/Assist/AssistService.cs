using BlogManager.Application.Common;
using BlogManager.Domain.Posts;
using FluentValidation;

namespace BlogManager.Application.Assist;

public sealed class SuggestionRequestValidator : AbstractValidator<SuggestionRequest>
{
    public SuggestionRequestValidator()
    {
        RuleFor(x => x.Content).Cascade(CascadeMode.Stop)
            .TrimmedLength("Content", Post.ContentMinLength, Post.ContentMaxLength);

        RuleFor(x => x.Title)
            .Must(title => title is null || title.Trim().Length <= Post.TitleMaxLength)
            .WithMessage($"Title must be at most {Post.TitleMaxLength} characters.");
    }
}

internal sealed class AssistService(IContentAssistant assistant, IValidator<SuggestionRequest> validator) : IAssistService
{
    public async Task<ContentSuggestions> SuggestAsync(SuggestionRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        return await assistant.SuggestAsync(request with { Title = request.Title?.Trim(), Content = request.Content!.Trim() }, cancellationToken);
    }
}
