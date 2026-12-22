namespace Kane.Common.Pagination;

/// <summary>
/// Página e tamanho pedidos pelo cliente. Nunca é erro: valores fora da faixa são corrigidos
/// (página mínima 1; tamanho padrão 20 e teto 50, para nenhuma listagem devolver a tabela inteira).
/// </summary>
public sealed record PaginationParameters(int Page = 1, int PageSize = PaginationParameters.DefaultPageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    public int EffectivePage => Math.Max(Page, 1);
    public int EffectivePageSize => PageSize < 1 ? DefaultPageSize : Math.Min(PageSize, MaxPageSize);
}
