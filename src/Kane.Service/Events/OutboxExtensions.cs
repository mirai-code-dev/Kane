using System.Text.Json;
using Kane.Database;
using Kane.Database.Entities;

namespace Kane.Service.Events;

public static class OutboxExtensions
{
    /// <summary>Contrato do JSON entre quem grava (Service) e quem entrega (Api).</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Só adiciona ao contexto: quem grava é o TransactionBehavior, junto com a mudança que causou o evento.</summary>
    public static void Publish<TEvent>(this KaneDbContext db, TEvent @event) =>
        db.OutboxMessages.Add(new OutboxMessage { Type = typeof(TEvent).Name, Payload = JsonSerializer.Serialize(@event, Json) });
}
