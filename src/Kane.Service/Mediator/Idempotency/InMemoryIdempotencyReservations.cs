using System.Collections.Concurrent;

namespace Kane.Service.Mediator.Idempotency;

public sealed class InMemoryIdempotencyReservations(TimeProvider clock) : IIdempotencyReservations
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(1);
    private const int PruneAbove = 1024;

    private sealed record Entry(DateTimeOffset ExpiresAt, object? Response);

    private readonly ConcurrentDictionary<Guid, Entry> _entries = new();

    public bool TryReserve(Guid key, out object? existingResponse)
    {
        var now = clock.GetUtcNow();
        if (_entries.Count > PruneAbove)
            Prune(now);

        var fresh = new Entry(now + Window, null);
        while (true)
        {
            if (_entries.TryAdd(key, fresh))
            {
                existingResponse = null;
                return true;
            }

            if (!_entries.TryGetValue(key, out var current))
                continue; // saiu entre as duas chamadas: tenta de novo

            if (current.ExpiresAt > now)
            {
                existingResponse = current.Response;
                return false;
            }

            // Vencida: troca só se ninguém trocou antes (comparação atômica).
            if (_entries.TryUpdate(key, fresh, current))
            {
                existingResponse = null;
                return true;
            }
        }
    }

    public void Complete(Guid key, object response) =>
        _entries[key] = new Entry(clock.GetUtcNow() + Window, response);

    public void Release(Guid key) => _entries.TryRemove(key, out _);

    private void Prune(DateTimeOffset now)
    {
        foreach (var (key, entry) in _entries)
        {
            if (entry.ExpiresAt <= now)
                _entries.TryRemove(new KeyValuePair<Guid, Entry>(key, entry));
        }
    }
}
