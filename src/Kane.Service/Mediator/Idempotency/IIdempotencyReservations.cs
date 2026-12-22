namespace Kane.Service.Mediator.Idempotency;

/// <summary>Primeiro nível: memória do processo, ~1 minuto. Barra duplicata concorrente sem gastar conexão.</summary>
public interface IIdempotencyReservations
{
    /// <summary>Reserva a chave. Se já existe, devolve a resposta já pronta (<c>null</c> enquanto o primeiro ainda roda).</summary>
    bool TryReserve(Guid key, out object? existingResponse);

    void Complete(Guid key, object response);

    void Release(Guid key);
}
