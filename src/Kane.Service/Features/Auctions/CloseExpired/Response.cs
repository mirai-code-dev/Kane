namespace Kane.Service.Features.Auctions.CloseExpired;

/// <param name="Closed">Quantos leilões foram encerrados nesta chamada.</param>
public sealed record Response(int Closed);
