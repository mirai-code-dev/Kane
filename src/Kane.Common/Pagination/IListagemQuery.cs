namespace Kane.Common.Pagination;

/// <summary>Quem pagina, ordena e conta é o <c>ToPagedAsync</c>: ninguém faz Skip/Take ou ordenação à mão no handler.</summary>
public interface IListagemQuery<TEntity>
{
    PaginationParameters Pagination { get; }

    IQueryable<TEntity> Processar(IQueryable<TEntity> source);
}
