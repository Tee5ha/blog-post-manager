using BlogManager.Application.Common;
using BlogManager.Domain.Posts;

namespace BlogManager.Application.Posts;

public interface IPostService
{
    Task<PagedResponse<PostSummaryDto>> ListAsync(PostListQuery query, CancellationToken cancellationToken);

    Task<Versioned<PostDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Versioned<PostDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken);

    Task<Versioned<PostDto>> CreateAsync(SavePostRequest request, CancellationToken cancellationToken);

    Task<Versioned<PostDto>> UpdateAsync(Guid id, SavePostRequest request, uint? expectedVersion, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task<Versioned<PostDto>> RestoreAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<TagDto>> GetTagsAsync(CancellationToken cancellationToken);
}

public interface IPostRepository
{
    Task<Post?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Post?> FindBySlugAsync(string slug, CancellationToken cancellationToken);

    Task<Post?> FindForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task<Post?> FindDeletedForUpdateAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<PostSummaryDto>> ListAsync(PostListCriteria criteria, CancellationToken cancellationToken);

    Task<int> CountPublishedByAuthorAsync(Guid authorId, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetSlugsStartingWithAsync(string baseSlug, CancellationToken cancellationToken);

    void Add(Post post);
}

public interface ITagRepository
{
    Task<IReadOnlyList<Tag>> GetOrCreateAsync(IReadOnlyCollection<string> names, CancellationToken cancellationToken);

    Task<IReadOnlyList<TagDto>> GetPublishedCountsAsync(CancellationToken cancellationToken);
}

public interface IPostAuthorization
{
    Task<bool> CanManageAsync(Post post);
}
