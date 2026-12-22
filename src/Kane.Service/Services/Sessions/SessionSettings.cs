namespace Kane.Service.Services.Sessions;

public sealed class SessionSettings
{
    public long InitialCredits { get; init; } = 10_000;

    /// <summary>Depois deste prazo o Worker apaga o participante.</summary>
    public TimeSpan Lifetime { get; init; } = TimeSpan.FromHours(24);

    public void EnsureValid()
    {
        if (InitialCredits <= 0)
            throw new InvalidOperationException("Session:InitialCredits deve ser maior que zero.");
        if (Lifetime <= TimeSpan.Zero)
            throw new InvalidOperationException("Session:Lifetime deve ser maior que zero.");
    }
}
