namespace Kane.Service.Features.Sessions.Start;

public sealed record Response(Guid ParticipantId, string DisplayName, long Credits, DateTimeOffset ExpiresAt, string Token);
