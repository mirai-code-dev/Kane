namespace Kane.Service.Services.Bots;

/// <summary>Configurável em <c>Bots</c> no appsettings do Worker; <c>Enabled=false</c> desliga.</summary>
public sealed class BotSettings
{
    public bool Enabled { get; set; } = true;
    public int Count { get; set; } = 5;
    public int TargetOpenAuctions { get; set; } = 6;
    public long Credits { get; set; } = 10_000;
    public long RefillBelow { get; set; } = 2_000;
    public double BidChance { get; set; } = 0.35;
    public int TickSeconds { get; set; } = 3;

    public void EnsureValid()
    {
        if (Count is < 1 or > 50) throw new InvalidOperationException("Bots:Count deve estar entre 1 e 50.");
        if (TargetOpenAuctions < 0) throw new InvalidOperationException("Bots:TargetOpenAuctions não pode ser negativo.");
        if (Credits <= 0) throw new InvalidOperationException("Bots:Credits deve ser positivo.");
        if (RefillBelow < 0 || RefillBelow > Credits) throw new InvalidOperationException("Bots:RefillBelow deve estar entre 0 e Credits.");
        if (BidChance is < 0 or > 1) throw new InvalidOperationException("Bots:BidChance deve estar entre 0 e 1.");
        if (TickSeconds < 1) throw new InvalidOperationException("Bots:TickSeconds deve ser pelo menos 1.");
    }
}
