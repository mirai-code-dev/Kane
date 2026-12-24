using Kane.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Kane.Api.Hubs;

/// <summary>Só empurra eventos; dar lance é <c>POST</c>, para passar pelo pipeline e pelo banco.</summary>
[Authorize]
public sealed class AuctionsHub(AuctionPresence presence, KaneDbContext db) : Hub
{
    public const string Path = "/hubs/auctions";

    private string User() => Context.UserIdentifier ?? Context.ConnectionId;

    public static string Group(Guid auctionId) => $"auction-{auctionId:N}";

    /// <summary>Devolve quantos participantes estão na sala, já contando quem entrou. Só existe sala de leilão que existe, e cada
    /// conexão tem um teto de salas: o id vem do cliente e cada sala nova ocupa memória.</summary>
    public async Task<int> JoinAuction(Guid auctionId)
    {
        if (!await db.Auctions.AsNoTracking().AnyAsync(a => a.Id == auctionId, Context.ConnectionAborted))
            throw new HubException("Leilão não encontrado.");
        var count = presence.Join(auctionId, Context.ConnectionId, User())
            ?? throw new HubException("Salas demais abertas nesta conexão.");
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(auctionId));
        await Clients.OthersInGroup(Group(auctionId)).SendAsync("Watchers", auctionId, count);
        return count;
    }

    public override async Task OnConnectedAsync()
    {
        if (!presence.Connect(User(), Context.ConnectionId))
        {
            Context.Abort();
            return;
        }
        await base.OnConnectedAsync();
    }

    public async Task LeaveAuction(Guid auctionId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(auctionId));
        await Clients.Group(Group(auctionId)).SendAsync("Watchers", auctionId, presence.Leave(auctionId, Context.ConnectionId));
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        presence.Disconnect(User(), Context.ConnectionId);
        foreach (var (auctionId, count) in presence.LeaveAll(Context.ConnectionId))
            await Clients.Group(Group(auctionId)).SendAsync("Watchers", auctionId, count);
        await base.OnDisconnectedAsync(exception);
    }
}
