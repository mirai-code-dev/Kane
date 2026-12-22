namespace Kane.Common.Pagination;

public sealed record PaginationMetadata(int CurrentPage, int PageSize, int TotalPages, int TotalCount);

public sealed record PagedResponse<T>(IReadOnlyList<T> Data, PaginationMetadata Pagination)
{
    /// <summary>Troca o tipo do item (entidade para resumo) mantendo os metadados.</summary>
    public PagedResponse<TOut> Map<TOut>(Func<T, TOut> map) => new([.. Data.Select(map)], Pagination);
}
