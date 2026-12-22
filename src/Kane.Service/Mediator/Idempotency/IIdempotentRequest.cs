namespace Kane.Service.Mediator.Idempotency;

/// <summary>A chave vem da borda, derivada dos dados, e o Validator recusa <c>Guid.Empty</c>.
/// Só em Command: a chave gravada precisa do rollback (um teste de arquitetura confere).</summary>
public interface IIdempotentRequest
{
    Guid IdempotencyKey { get; }
}
