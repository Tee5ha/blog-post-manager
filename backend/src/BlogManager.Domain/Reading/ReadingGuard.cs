using BlogManager.Domain.Common;

namespace BlogManager.Domain.Reading;

internal static class ReadingGuard
{
    public static void Ids(Guid userId, Guid postId)
    {
        if (userId == Guid.Empty)
        {
            throw new DomainException("userId", "A reader is required.");
        }

        if (postId == Guid.Empty)
        {
            throw new DomainException("postId", "A post is required.");
        }
    }
}
