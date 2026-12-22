using Kane.Common.Helpers;

namespace Kane.Database.Entities;

/// <summary>
/// Base das entidades com Id próprio: o Id nasce no <c>new</c>, sequencial para o SQL Server (<see cref="SequentialGuid"/>),
/// sem o código de cada entidade ou handler lembrar de gerar. Caso específico (reaproveitar um Id existente) é só atribuir
/// <c>Id</c> no inicializador. Fora da base fica quem tem chave derivada, como <see cref="IdempotencyRecord"/>.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; set; } = SequentialGuid.Create();
}
