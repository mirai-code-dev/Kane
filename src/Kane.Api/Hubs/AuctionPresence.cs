namespace Kane.Api.Hubs;

/// <summary>Quem está com a tela do leilão aberta. Em memória, como o resto do tempo real: pressupõe UMA instância do Api. Conta
/// participantes, não abas.</summary>
public sealed class AuctionPresence
{
    /// <summary>A tela abre uma sala por vez; sem teto, uma conexão só encheria a memória de salas.</summary>
    public const int MaxRoomsPerConnection = 10;

    /// <summary>Cada conexão é um WebSocket aberto; sem teto, um participante só abriria quantas quisesse.</summary>
    public const int MaxConnectionsPerUser = 5;

    private readonly Lock _gate = new();
    private readonly Dictionary<string, HashSet<string>> _connectionsByUser = [];
    private readonly Dictionary<Guid, Dictionary<string, string>> _rooms = [];
    private readonly Dictionary<string, HashSet<Guid>> _roomsByConnection = [];

    /// <summary>Devolve <c>false</c> quando o usuário já está no teto de conexões e esta não deve ficar aberta.</summary>
    public bool Connect(string user, string connectionId)
    {
        lock (_gate)
        {
            if (!_connectionsByUser.TryGetValue(user, out var connections))
                _connectionsByUser[user] = connections = [];
            if (connections.Count >= MaxConnectionsPerUser)
                return false;
            connections.Add(connectionId);
            return true;
        }
    }

    public void Disconnect(string user, string connectionId)
    {
        lock (_gate)
        {
            if (_connectionsByUser.TryGetValue(user, out var connections) && connections.Remove(connectionId) && connections.Count == 0)
                _connectionsByUser.Remove(user);
        }
    }

    /// <summary>Devolve <c>null</c> quando a conexão já está no teto de salas e não entrou.</summary>
    public int? Join(Guid auctionId, string connectionId, string participant)
    {
        lock (_gate)
        {
            if (!_roomsByConnection.TryGetValue(connectionId, out var joined))
                _roomsByConnection[connectionId] = joined = [];
            if (!joined.Contains(auctionId) && joined.Count >= MaxRoomsPerConnection)
                return null;

            joined.Add(auctionId);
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
            if (_roomsByConnection.TryGetValue(connectionId, out var joined) && joined.Remove(auctionId) && joined.Count == 0)
                _roomsByConnection.Remove(connectionId);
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
            if (!_roomsByConnection.Remove(connectionId, out var joined))
                return changed;
            foreach (var auctionId in joined)
            {
                if (!_rooms.TryGetValue(auctionId, out var room))
                    continue;
                room.Remove(connectionId);
                if (room.Count == 0)
                    _rooms.Remove(auctionId);
                changed.Add((auctionId, Count(room)));
            }
            return changed;
        }
    }

    private static int Count(Dictionary<string, string> room) => room.Values.Distinct().Count();
}
