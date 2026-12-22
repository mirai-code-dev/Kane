using Kane.Common.Idempotency;
using Kane.Service.Exceptions;
using Kane.Service.Mediator.Behaviors;
using Kane.Service.Mediator.Idempotency;
using Mediator;

namespace Kane.Service.Tests.Mediator;

public sealed record IdempotentQuery(Guid IdempotencyKey) : IQuery<int>, IIdempotentRequest;

public sealed class FakeClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;
    public override DateTimeOffset GetUtcNow() => _now;
    public void Advance(TimeSpan by) => _now += by;
}

public class IdempotencyKeysTests
{
    [Fact]
    public void Mesmos_dados_geram_a_mesma_chave() =>
        Assert.Equal(IdempotencyKeys.Derive("PlaceBid", "ana", 7, 100L), IdempotencyKeys.Derive("PlaceBid", "ana", 7, 100L));

    [Fact]
    public void Dado_diferente_gera_chave_diferente()
    {
        var baseKey = IdempotencyKeys.Derive("PlaceBid", "ana", 7, 100L);
        Assert.NotEqual(baseKey, IdempotencyKeys.Derive("PlaceBid", "bia", 7, 100L));
        Assert.NotEqual(baseKey, IdempotencyKeys.Derive("PlaceBid", "ana", 7, 110L));
        Assert.NotEqual(baseKey, IdempotencyKeys.Derive("OutraOperacao", "ana", 7, 100L));
    }

    [Fact]
    public void Separador_evita_colisao_entre_partes_coladas() =>
        Assert.NotEqual(IdempotencyKeys.Derive("Op", "ab", "c"), IdempotencyKeys.Derive("Op", "a", "bc"));

    [Fact]
    public void Chave_nunca_e_vazia() => Assert.NotEqual(Guid.Empty, IdempotencyKeys.Derive("Op"));
}

public class InMemoryIdempotentBehaviorTests
{
    private static readonly Guid Key = Guid.NewGuid();

    private static (InMemoryIdempotentBehavior<IdempotentQuery, int> Sut, FakeClock Clock) Create()
    {
        var clock = new FakeClock(DateTimeOffset.UtcNow);
        return (new InMemoryIdempotentBehavior<IdempotentQuery, int>(new InMemoryIdempotencyReservations(clock)), clock);
    }

    private static ValueTask<int> Run(InMemoryIdempotentBehavior<IdempotentQuery, int> sut, MessageHandlerDelegate<IdempotentQuery, int> next) =>
        sut.Handle(new IdempotentQuery(Key), next, CancellationToken.None);

    [Fact]
    public async Task Request_sem_o_marker_passa_direto()
    {
        var sut = new InMemoryIdempotentBehavior<PublicQuery, int>(new InMemoryIdempotencyReservations(TimeProvider.System));
        var probe = new NextProbe<PublicQuery>();

        await sut.Handle(new PublicQuery(), probe.Delegate, CancellationToken.None);
        await sut.Handle(new PublicQuery(), probe.Delegate, CancellationToken.None);

        Assert.Equal(2, probe.Calls);
    }

    [Fact]
    public async Task Repeticao_depois_de_pronto_devolve_a_mesma_resposta_sem_rodar_de_novo()
    {
        var (sut, _) = Create();
        var calls = 0;
        MessageHandlerDelegate<IdempotentQuery, int> next = (_, _) => ValueTask.FromResult(++calls * 100);

        var first = await Run(sut, next);
        var second = await Run(sut, next);

        Assert.Equal(100, first);
        Assert.Equal(100, second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Duplicata_enquanto_o_primeiro_roda_vira_409()
    {
        var (sut, _) = Create();
        var gate = new TaskCompletionSource<int>();
        var primeiro = Run(sut, (_, _) => new ValueTask<int>(gate.Task));

        await Assert.ThrowsAsync<ConflictException>(async () => await Run(sut, (_, _) => ValueTask.FromResult(1)));

        gate.SetResult(7);
        Assert.Equal(7, await primeiro);
    }

    [Fact]
    public async Task Falha_libera_a_chave_e_a_proxima_tentativa_roda()
    {
        var (sut, _) = Create();
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await Run(sut, (_, _) => throw new InvalidOperationException("falhou")));

        Assert.Equal(5, await Run(sut, (_, _) => ValueTask.FromResult(5)));
    }

    [Fact]
    public async Task Depois_da_janela_a_chave_volta_a_rodar()
    {
        var (sut, clock) = Create();
        await Run(sut, (_, _) => ValueTask.FromResult(1));

        clock.Advance(InMemoryIdempotencyReservations.Window + TimeSpan.FromSeconds(1));

        Assert.Equal(2, await Run(sut, (_, _) => ValueTask.FromResult(2)));
    }
}
