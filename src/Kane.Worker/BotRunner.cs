using Kane.Common.Pagination;
using Kane.Infrastructure;
using Kane.Service.Exceptions;
using Kane.Service.Services.Bots;
using Mediator;
using CreateAuction = Kane.Service.Features.Auctions.Create;
using PlaceBid = Kane.Service.Features.Bids.Place;
using Prepare = Kane.Service.Features.Bots.Prepare;
using Search = Kane.Service.Features.Auctions.Search;

namespace Kane.Worker;

/// <summary>
/// Um ciclo do bot: prepara os bots, olha os leilões abertos, pede um plano à <see cref="BotStrategy"/> e executa cada jogada
/// pelos casos de uso, num escopo próprio e como o bot que joga. Erro de regra (409 por lance coberto, saldo, corrida) é normal
/// num jogo concorrente: vira log de debug e o ciclo segue.
/// </summary>
public sealed class BotRunner(IServiceScopeFactory scopes, BotSettings settings, BotStrategy strategy, TimeProvider clock, ILogger<BotRunner> logger)
{
    private const int PageSize = PaginationParameters.MaxPageSize;

    public async Task RunOnceAsync(Random random, CancellationToken ct)
    {
        try
        {
            await PlayAsync(random, ct);
        }
        catch (AppException ex)
        {
            // Preparar os bots ou listar os leilões também pode esbarrar numa corrida normal (RowVersion): o ciclo seguinte refaz.
            logger.LogDebug("Ciclo do bot recusado ({Status}): {Message}", ex.StatusCode, ex.Message);
        }
    }

    private async Task PlayAsync(Random random, CancellationToken ct)
    {
        var bots = await SendAsync(null, new Prepare.Command(settings.Count, settings.Credits, settings.RefillBelow), ct);

        var open = await SendAsync(bots.Bots[0].Id, new Search.Query(null, "Open", new PaginationParameters(1, PageSize)), ct);
        var auctions = open.Data
            .Select(a => new AuctionView(a.Id, a.CreatorParticipantId, a.LeaderParticipantId, a.NextMinimumBid, a.MinIncrement, a.EndsAt))
            .ToList();

        var moves = strategy.Plan([.. bots.Bots.Select(b => new BotView(b.Id, b.AvailableCredits))], auctions, random, clock.GetUtcNow());
        foreach (var move in moves)
        {
            try
            {
                await ExecuteAsync(move, ct);
            }
            catch (AppException ex)
            {
                logger.LogDebug("Jogada do bot recusada ({Status}): {Message}", ex.StatusCode, ex.Message);
            }
        }
    }

    private Task ExecuteAsync(BotMove move, CancellationToken ct) => move switch
    {
        CreateAuctionMove m => SendAsync(m.BotId, new CreateAuction.Command(m.Title, m.Description, m.StartingPrice, m.MinIncrement, m.DurationMinutes), ct),
        PlaceBidMove m => SendAsync(m.BotId, PlaceBid.Command.For(m.BotId, m.AuctionId, m.Amount), ct),
        _ => throw new InvalidOperationException($"Jogada desconhecida: {move.GetType().Name}."),
    };

    /// <summary>Um escopo por comando; <paramref name="actAs"/> nulo é o sistema puro (preparar os bots).</summary>
    private async Task<TResponse> SendAsync<TResponse>(Guid? actAs, ICommand<TResponse> command, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        Prepare(scope, actAs);
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, ct);
    }

    private async Task<TResponse> SendAsync<TResponse>(Guid? actAs, IQuery<TResponse> query, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        Prepare(scope, actAs);
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(query, ct);
    }

    private static void Prepare(AsyncServiceScope scope, Guid? actAs)
    {
        if (actAs is { } id)
            scope.ServiceProvider.GetRequiredService<SystemAuthenticationContext>().ActAs(id);
    }
}
