namespace BlogManager.Application.Common;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount);

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public static class PagedResponse
{
    public static PagedResponse<T> Create<T>(IReadOnlyList<T> items, int page, int pageSize, int totalCount) =>
        new(items, page, pageSize, totalCount, totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize));
}

public sealed record Versioned<T>(T Value, uint Version);
