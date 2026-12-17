using BlogManager.Application.Common;
using BlogManager.Domain.Posts;
using FluentValidation;

namespace BlogManager.Application.Posts;

internal sealed class PostService(
    IPostRepository posts,
    ITagRepository tags,
    IUnitOfWork unitOfWork,
    IPostAuthorization authorization,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<SavePostRequest> saveValidator,
    IValidator<PostListQuery> queryValidator) : IPostService
{
    public async Task<PagedResponse<PostSummaryDto>> ListAsync(PostListQuery query, CancellationToken cancellationToken)
    {
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        var mine = query.Author == "me";
        var authorId = mine
            ? currentUser.UserId ?? throw new UnauthorizedException("Sign in to see your own posts.")
            : query.AuthorId;

        var criteria = new PostListCriteria(
            query.Page,
            query.PageSize,
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            query.Tag is null ? null : Tag.Normalize(query.Tag),
            ParseSort(query.Sort),
            authorId,
            IncludeDrafts: mine);

        var result = await posts.ListAsync(criteria, cancellationToken);
        return PagedResponse.Create(result.Items, query.Page, query.PageSize, result.TotalCount);
    }

    public async Task<Versioned<PostDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var post = await posts.FindByIdAsync(id, cancellationToken);
        return await ToVisibleAsync(post);
    }

    public async Task<Versioned<PostDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var post = await posts.FindBySlugAsync(slug.Trim().ToLowerInvariant(), cancellationToken);
        return await ToVisibleAsync(post);
    }

    public async Task<Versioned<PostDto>> CreateAsync(SavePostRequest request, CancellationToken cancellationToken)
    {
        var authorId = currentUser.UserId ?? throw new UnauthorizedException();
        await saveValidator.ValidateAndThrowAsync(request, cancellationToken);

        var baseSlug = SlugGenerator.FromTitle(request.Title!.Trim());
        var takenSlugs = await posts.GetSlugsStartingWithAsync(baseSlug, cancellationToken);
        var postTags = await ResolveTagsAsync(request.Tags, cancellationToken);

        var post = Post.Create(
            authorId,
            request.Title,
            SlugGenerator.MakeUnique(baseSlug, takenSlugs),
            request.Content!,
            request.Excerpt,
            request.Status!.Value,
            postTags,
            clock.UtcNow);

        posts.Add(post);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(post.Id, cancellationToken);
    }

    public async Task<Versioned<PostDto>> UpdateAsync(Guid id, SavePostRequest request, uint? expectedVersion, CancellationToken cancellationToken)
    {
        if (expectedVersion is null)
        {
            throw new PreconditionRequiredException();
        }

        await saveValidator.ValidateAndThrowAsync(request, cancellationToken);

        var post = await posts.FindForUpdateAsync(id, cancellationToken) ?? throw new NotFoundException("Post not found.");
        await EnsureCanManageAsync(post);

        if (post.Version != expectedVersion)
        {
            throw new PreconditionFailedException();
        }

        var postTags = await ResolveTagsAsync(request.Tags, cancellationToken);
        post.Update(request.Title!, request.Content!, request.Excerpt, request.Status!.Value, postTags, clock.UtcNow);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(post.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var post = await posts.FindForUpdateAsync(id, cancellationToken) ?? throw new NotFoundException("Post not found.");
        await EnsureCanManageAsync(post);

        post.Delete(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<Versioned<PostDto>> RestoreAsync(Guid id, CancellationToken cancellationToken)
    {
        var post = await posts.FindDeletedForUpdateAsync(id, cancellationToken) ?? throw new NotFoundException("Post not found.");
        await EnsureCanManageAsync(post);

        post.Restore(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(post.Id, cancellationToken);
    }

    public Task<IReadOnlyList<TagDto>> GetTagsAsync(CancellationToken cancellationToken) =>
        tags.GetPublishedCountsAsync(cancellationToken);

    private static PostSort ParseSort(string sort) => sort switch
    {
        PostSortNames.Oldest => PostSort.Oldest,
        PostSortNames.Title => PostSort.Title,
        _ => PostSort.Newest,
    };

    private async Task<Versioned<PostDto>> ToVisibleAsync(Post? post)
    {
        if (post is null || (post.Status == PostStatus.Draft && !await authorization.CanManageAsync(post)))
        {
            throw new NotFoundException("Post not found.");
        }

        return new Versioned<PostDto>(PostMapper.ToDetail(post), post.Version);
    }

    private async Task EnsureCanManageAsync(Post post)
    {
        if (await authorization.CanManageAsync(post))
        {
            return;
        }

        if (post.Status == PostStatus.Draft)
        {
            throw new NotFoundException("Post not found.");
        }

        throw new ForbiddenException("Only the author or an admin can change this post.");
    }

    private async Task<IReadOnlyList<Tag>> ResolveTagsAsync(IReadOnlyList<string>? names, CancellationToken cancellationToken)
    {
        var normalized = (names ?? []).Select(Tag.Normalize).Distinct(StringComparer.Ordinal).ToList();
        return normalized.Count == 0 ? [] : await tags.GetOrCreateAsync(normalized, cancellationToken);
    }
}
