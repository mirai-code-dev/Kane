using Kane.Common.Helpers;

namespace Kane.Database.Entities;

/// <summary>O Id nasce no <c>new</c>, sequencial para o SQL Server (<see cref="SequentialGuid"/>). Fora da base fica quem tem chave derivada, como <see cref="IdempotencyRecord"/>.</summary>
public abstract class Entity
{
    public Guid Id { get; set; } = SequentialGuid.Create();
}
