namespace Kane.Api.Hubs;

/// <summary>Quem está com a tela do leilão aberta. Em memória, como o resto do tempo real: pressupõe UMA instância do Api. Conta
/// participantes, não abas.</summary>
public sealed class AuctionPresence
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, Dictionary<string, string>> _rooms = [];

    public int Join(Guid auctionId, string connectionId, string participant)
    {
        lock (_gate)
        {
            if (!_rooms.TryGetValue(auctionId, out var room))
                _rooms[auctionId] = room = [];
            room[connectionId] = participant;
            return Count(room);
        }
    }

    public int Leave(Guid auctionId, string connectionId)
    {
        lock (_gate)
        {
            if (!_rooms.TryGetValue(auctionId, out var room))
                return 0;
            room.Remove(connectionId);
            if (room.Count == 0)
                _rooms.Remove(auctionId);
            return Count(room);
        }
    }

    /// <summary>Conexão que caiu sai de todas as salas de uma vez.</summary>
    public IReadOnlyList<(Guid AuctionId, int Count)> LeaveAll(string connectionId)
    {
        lock (_gate)
        {
            var changed = new List<(Guid, int)>();
            foreach (var (auctionId, room) in _rooms.ToList())
            {
                if (!room.Remove(connectionId))
                    continue;
                if (room.Count == 0)
                    _rooms.Remove(auctionId);
                changed.Add((auctionId, Count(room)));
            }
            return changed;
        }
    }

    private static int Count(Dictionary<string, string> room) => room.Values.Distinct().Count();
}
