namespace Kane.Service.Mediator.Idempotency;

/// <summary>Primeiro nível da idempotência: memória do processo, ~1 minuto. Barra duplicata concorrente e retentativa imediata sem gastar conexão.</summary>
public interface IIdempotencyReservations
{
    /// <summary>Reserva a chave. Se já existe, devolve a resposta já pronta (<c>null</c> enquanto o primeiro ainda roda).</summary>
    bool TryReserve(Guid key, out object? existingResponse);

    /// <summary>Guarda a resposta de quem terminou, para as repetições dentro da janela.</summary>
    void Complete(Guid key, object response);

    /// <summary>Falhou: libera a chave, a próxima tentativa roda normal.</summary>
    void Release(Guid key);
}
