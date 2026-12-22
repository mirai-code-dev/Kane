using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Kane.Api.Hubs;

/// <summary>Só empurra eventos; dar lance é <c>POST</c>, para passar pelo pipeline e pelo banco.</summary>
[Authorize]
public sealed class AuctionsHub : Hub
{
    public const string Path = "/hubs/auctions";

    public static string Group(Guid auctionId) => $"auction-{auctionId:N}";

    public Task JoinAuction(Guid auctionId) => Groups.AddToGroupAsync(Context.ConnectionId, Group(auctionId));

    public Task LeaveAuction(Guid auctionId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(auctionId));
}
