namespace Kane.Service.Mediator.Idempotency;

/// <summary>
/// Command que pode chegar repetido (duplo clique, retentativa de rede). A chave vem da borda, derivada dos dados
/// (<c>IdempotencyKeys.Derive</c>), e o Validator recusa <c>Guid.Empty</c>. Só faz sentido em Command: a chave gravada
/// precisa do rollback para ser desfeita junto com o efeito (um teste de arquitetura confere).
/// </summary>
public interface IIdempotentRequest
{
    Guid IdempotencyKey { get; }
}
