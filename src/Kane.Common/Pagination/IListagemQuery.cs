namespace Kane.Common.Pagination;

/// <summary>
/// Toda listagem é paginada. A Query só descreve o filtro (apenas os campos preenchidos); quem pagina, ordena e conta
/// é o <c>ToPagedAsync</c>, para ninguém fazer Skip/Take ou ordenação à mão no handler.
/// </summary>
public interface IListagemQuery<TEntity>
{
    PaginationParameters Pagination { get; }

    IQueryable<TEntity> Processar(IQueryable<TEntity> source);
}
