namespace Kane.Service.Services.Sessions;

/// <summary>Regras da sessão anônima de demonstração. O host lê a configuração e passa este objeto pronto.</summary>
public sealed class SessionSettings
{
    /// <summary>Créditos fictícios com que cada sessão começa.</summary>
    public long InitialCredits { get; init; } = 10_000;

    /// <summary>Quanto a sessão (e o token) dura; depois o Worker apaga o participante.</summary>
    public TimeSpan Lifetime { get; init; } = TimeSpan.FromHours(24);

    public void EnsureValid()
    {
        if (InitialCredits <= 0)
            throw new InvalidOperationException("Session:InitialCredits deve ser maior que zero.");
        if (Lifetime <= TimeSpan.Zero)
            throw new InvalidOperationException("Session:Lifetime deve ser maior que zero.");
    }
}
