using Kane.Common.Pagination;
using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kane.Database.Extensions;

public static class PagedQueryableExtensions
{
    /// <summary>
    /// Filtra (Processar), ordena, conta e fatia, nesta ordem. A ordem é fixa: o mais novo primeiro e o Id como desempate,
    /// porque Skip/Take sem ordem total devolve páginas instáveis. Página além da última não é erro: volta vazia,
    /// com o total real, sem consultar a página.
    /// </summary>
    public static async Task<PagedResponse<T>> ToPagedAsync<T>(this IQueryable<T> source, IListagemQuery<T> query, CancellationToken ct)
        where T : class, ICreatedAt
    {
        var page = query.Pagination.EffectivePage;
        var size = query.Pagination.EffectivePageSize;

        var filtered = query.Processar(source);
        var total = await filtered.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(total / (double)size);
        var metadata = new PaginationMetadata(page, size, totalPages, total);
        if (page > totalPages)
            return new PagedResponse<T>([], metadata);

        var data = await filtered
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => EF.Property<Guid>(x, "Id"))
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);
        return new PagedResponse<T>(data, metadata);
    }
}
