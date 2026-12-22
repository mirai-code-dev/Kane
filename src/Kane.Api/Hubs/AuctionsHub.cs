using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Kane.Api.Hubs;

/// <summary>
/// Canal em tempo real. O cliente entra no grupo de um leilão para ver os lances dele; o servidor empurra
/// <c>BidPlaced</c> e <c>AuctionClosed</c> para o grupo e <c>Outbid</c> só para quem perdeu a liderança.
/// O hub não tem regra de negócio e não recebe lances: dar lance é <c>POST</c> (passa pelo pipeline e pelo banco).
/// </summary>
[Authorize]
public sealed class AuctionsHub : Hub
{
    public const string Path = "/hubs/auctions";

    public static string Group(Guid auctionId) => $"auction-{auctionId:N}";

    public Task JoinAuction(Guid auctionId) => Groups.AddToGroupAsync(Context.ConnectionId, Group(auctionId));

    public Task LeaveAuction(Guid auctionId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(auctionId));
}
