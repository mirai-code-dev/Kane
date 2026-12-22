namespace Kane.Service.Features.Questions.List;

public sealed record QuestionItem(
    Guid Id,
    Guid AskerParticipantId,
    string AskerDisplayName,
    string Text,
    string? Answer,
    DateTimeOffset CreatedAt,
    DateTimeOffset? AnsweredAt);
